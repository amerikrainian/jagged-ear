using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using Mono.CSharp;

namespace JaggedEar.Dev
{
    /// <summary>
    /// Wraps the Mono.CSharp evaluator (third_party/monocsharp: C# 7.2, access checks off, so private
    /// game members read and write directly) so the dev driver can POST arbitrary C# and run it against
    /// the live game. State persists across calls (usings, variables defined in one eval are visible to
    /// the next), so the session behaves like a REPL. Evaluated code sees every loaded assembly: the
    /// game, Unity, BepInEx, Harmony, Contracts, and the LIVE generation's Core and Module (byte-loaded
    /// assemblies are referenced as loaded, no file needed). Older generations are left out on purpose:
    /// they hold the same type names, which the compiler would call ambiguous. A reload therefore
    /// starts a fresh evaluator (<see cref="Reset"/>), its variables gone.
    /// <para>What the evaluated code writes to the console comes back in the response. The capture
    /// swaps Mono's own <c>Console.stdout</c>/<c>stderr</c> fields for the eval's length and never calls
    /// <c>Console.SetOut</c>: BepInEx 5 patches that to repoint its console log writer instead, and a
    /// "restore" through it would point the writer at itself (the next console line then recursing
    /// until the game dies).</para>
    ///
    /// MUST be used from the Unity main thread: evaluated code routinely touches Unity objects.
    /// </summary>
    internal sealed class CSharpEvaluator
    {
        // The usings every session starts with.
        private const string DefaultUsings =
            "using System; using System.Linq; using System.Reflection; using System.Collections.Generic; "
            + "using UnityEngine; using UnityEngine.UI; using TMPro;";

        // The compiler's own copies and the framework it references by itself.
        private static readonly HashSet<string> Skip = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "mscorlib", "System", "System.Core", "System.Xml", "mcs", "Mono.CSharp",
        };

        // Mono's Console keeps its writers in these; null on a runtime that does not (no capture then).
        private static readonly FieldInfo StdOut = typeof(Console).GetField("stdout", BindingFlags.Static | BindingFlags.NonPublic);
        private static readonly FieldInfo StdErr = typeof(Console).GetField("stderr", BindingFlags.Static | BindingFlags.NonPublic);

        // The evaluator's own console chatter on redefining a variable, not the code's output.
        private const string Chatter = "replacing fieldspec for ";

        private readonly Func<Assembly[]> _liveGeneration;
        private readonly StringWriter _report = new StringWriter();
        private Evaluator _evaluator;

        /// <param name="liveGeneration">The live generation's own assemblies (Core, Module); every other
        /// assembly of the reloadable names is an older generation and is not referenced.</param>
        public CSharpEvaluator(Func<Assembly[]> liveGeneration)
        {
            _liveGeneration = liveGeneration;
        }

        /// <summary>Drop REPL state so the next Eval rebuilds it against the live generation.</summary>
        public void Reset()
        {
            _evaluator = null;
        }

        private void Initialize()
        {
            var settings = new CompilerSettings
            {
                Version = LanguageVersion.Latest,
                GenerateDebugInfo = false,
                StdLib = true,
                Target = Target.Library,
                WarningLevel = 0,
                EnhancedWarnings = false,
                Unsafe = true,
            };
            _report.GetStringBuilder().Length = 0;
            var context = new CompilerContext(settings, new StreamReportPrinter(_report));
            _evaluator = new Evaluator(context)
            {
                // Mono's default host class (InteractiveBase) brings helpers into scope that shadow game
                // names: its Time(Action) method hides UnityEngine.Time.
                InteractiveBaseClass = typeof(EvalBase),
            };

            var live = new HashSet<Assembly>(_liveGeneration() ?? new Assembly[0]);
            foreach (Assembly asm in AppDomain.CurrentDomain.GetAssemblies())
            {
                if (asm == null || asm.IsDynamic) continue;
                string name = asm.GetName().Name;
                if (Skip.Contains(name)) continue;
                if (IsReloadable(name) && !live.Contains(asm)) continue;
                try { _evaluator.ReferenceAssembly(asm); }
                catch (Exception e) { Plugin.Log?.LogWarning("eval: could not reference " + name + ": " + e.Message); }
            }
            // A live generation not yet in the domain's list (it always is; belt and braces).
            foreach (Assembly asm in live)
                if (asm != null)
                    try { _evaluator.ReferenceAssembly(asm); }
                    catch (Exception e) { Plugin.Log?.LogWarning("eval: could not reference " + asm.GetName().Name + ": " + e.Message); }

            Captured(() => _evaluator.Run(DefaultUsings));
            TakeReport();
        }

        private static bool IsReloadable(string name)
            => name.StartsWith("JaggedEar.Core", StringComparison.Ordinal)
            || name.StartsWith("JaggedEar.Module", StringComparison.Ordinal);

        /// <summary>Compile a bool expression into a reusable delegate for the /wait endpoint, in the
        /// SAME session as /eval. Returns null on success with <paramref name="predicate"/> set, else
        /// the compile/exception text.</summary>
        public string CompilePredicate(string expression, out Func<bool> predicate)
        {
            predicate = null;
            if (_evaluator == null)
                Initialize();
            try
            {
                object result = null;
                bool set = false;
                string partial = null;
                Captured(() => partial = _evaluator.Evaluate("(System.Func<bool>)(() => (" + expression + "));", out result, out set));
                string report = TakeReport();
                if (partial != null)
                    return "[incomplete] the expression did not parse as a whole\n" + report;
                predicate = set ? result as Func<bool> : null;
                if (predicate != null) return null;
                return report.Length > 0 ? "[compile] " + report : "[error] expression did not yield a bool predicate\n";
            }
            catch (Exception e)
            {
                return "[exception] " + e + "\n" + TakeReport();
            }
        }

        /// <summary>Compile and run <paramref name="code"/>; return output + result/errors.</summary>
        public string Eval(string code)
        {
            if (_evaluator == null)
                Initialize();

            object value = null;
            bool hasValue = false;
            string partial = null;
            Exception thrown = null;

            // A statement list or an expression; a trailing expression without a semicolon is the
            // eval's value, as in a REPL.
            string captured = Captured(() =>
            {
                try { partial = _evaluator.Evaluate(code, out value, out hasValue); }
                catch (Exception e) { thrown = e; }
            });

            var sb = new StringBuilder();
            if (captured.Length > 0)
            {
                sb.Append(captured);
                if (!captured.EndsWith("\n"))
                    sb.Append('\n');
            }
            string report = TakeReport();
            if (report.Length > 0)
                sb.Append("[compile] ").Append(report);
            if (partial != null)
                sb.Append("[incomplete] the input ended mid-statement: ").Append(partial.Trim()).Append('\n');
            if (thrown != null)
                sb.Append("[exception] ").Append(thrown is TargetInvocationException && thrown.InnerException != null ? thrown.InnerException : thrown).Append('\n');
            if (hasValue)
                sb.Append("=> ").Append(value ?? "null").Append('\n');
            if (sb.Length == 0)
                sb.Append("(ok)\n");
            return sb.ToString();
        }

        // Run with the console writers swapped for a buffer; returns what was written, the evaluator's
        // chatter dropped.
        private static string Captured(Action run)
        {
            var output = new StringWriter();
            object origOut = StdOut?.GetValue(null);
            object origErr = StdErr?.GetValue(null);
            try
            {
                StdOut?.SetValue(null, output);
                StdErr?.SetValue(null, output);
                run();
            }
            finally
            {
                StdOut?.SetValue(null, origOut);
                StdErr?.SetValue(null, origErr);
            }
            var kept = new StringBuilder();
            foreach (string line in output.ToString().TrimEnd('\r', '\n').Split('\n'))
            {
                string l = line.TrimEnd('\r');
                if (l.StartsWith(Chatter, StringComparison.Ordinal)) continue;
                kept.Append(l).Append('\n');
            }
            return kept.ToString().Trim('\n').Length == 0 ? "" : kept.ToString();
        }

        // What the compiler reported since the last read (errors, and warnings at level 0: none).
        private string TakeReport()
        {
            var b = _report.GetStringBuilder();
            string text = b.ToString();
            b.Length = 0;
            if (text.Length > 0 && !text.EndsWith("\n")) text += "\n";
            return text;
        }
    }

    /// <summary>The evaluator's host class: empty, so nothing is in scope that the code does not name.</summary>
    public class EvalBase
    {
    }
}
