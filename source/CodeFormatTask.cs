using Microsoft.Build.Framework;
using Microsoft.Build.Utilities;
using System.IO;
using SysCol = System.Collections.Generic;

namespace ChaosBuild.CodeFormatter.Tasks
{
    /// <summary> Base class for various tasks performing code formatting on different scopes. </summary>
    public abstract class CodeFormatTask : Task
    {
        const string TM_FMT = "0.000";

        static readonly System.Globalization.CultureInfo culture = System.Globalization.CultureInfo.InvariantCulture;

        // This is a property used by MSBuild. MSBuild properties are usually written in PascalCase.
#pragma warning disable ChaosCC0102
        /// <summary>
        ///     Determines whether the build task checks for and logs file changes after applying each individual rule for each file.
        ///     This drastrically increases tool runtime and therefore build time.
        /// </summary>
        public bool Verbose { get; set; } = false;
#pragma warning restore ChaosCC0102

        /// <inheritdoc/>
        public override sealed bool Execute()
        {
            string taskName = $"{nameof(CodeFormatter)}.{GetType().Name}";

            Log.LogMessage(MessageImportance.High, $"Running {taskName}...");

            System.Diagnostics.Stopwatch tm = new System.Diagnostics.Stopwatch();
            tm.Start();

            DirectoryInfo root = GetRoot();
            if (root == null || !root.Exists)
            {
                Log.LogError("Root directory does not exist.");
                return false;
            }

            SysCol.IEnumerable<string> files = GetFilesToProcess(root);
            if (files == null)
            {
                Log.LogError("Failed to collect files to be processed.");
                return false;
            }

            RuleSet rules = GetRules();
            if (rules == null)
            {
                Log.LogError("Failed to retrieve ruleset.");
                return false;
            }

            Log.LogMessage(MessageImportance.High, $"  Applying Rules...");
            rules.ProcessFiles(new TaskLogger(Log), root, files, Verbose);

            tm.Stop();
            double elapsed = (double)tm.ElapsedTicks / System.Diagnostics.Stopwatch.Frequency;
            Log.LogMessage(MessageImportance.High, $"  {taskName} completed in {elapsed.ToString(TM_FMT, culture)} seconds.");

            return !Log.HasLoggedErrors;
        }

        /// <summary> Retrieve the directory the paths in <see cref="GetFilesToProcess"/> are relative to. </summary>
        /// <returns> The directory the paths in <see cref="GetFilesToProcess"/> are relative to. </returns>
        protected abstract DirectoryInfo GetRoot();

        /// <summary>
        ///     The files to be processed by the ruleset returned by <see cref="GetRules"/>.
        ///     The paths must be relative to <paramref name="relativeTo"/>.
        /// </summary>
        /// <param name="relativeTo">
        ///     The <see cref="DirectoryInfo"/> the returned paths must be relative to.
        ///     Guaranteed to exist.
        /// </param>
        /// <returns> Relative paths to the files to be processed. </returns>
        protected abstract SysCol.IEnumerable<string> GetFilesToProcess(DirectoryInfo relativeTo);

        /// <summary> The ruleset to be applied to the files returned by <see cref="GetFilesToProcess"/>. </summary>
        /// <returns> The ruleset to be applied. </returns>
        protected virtual RuleSet GetRules() => new RuleSets.Default();

        /// <summary> Returns whether the given <see cref="FileSystemInfo"/> exists and logs an error if not. </summary>
        /// <param name="fileSystemInfo"> The <see cref="FileSystemInfo"/> to be checked. </param>
        /// <param name="message">
        ///     The error message to be logged if <paramref name="fileSystemInfo"/> does not exist.
        ///     If null, a default message is generated.
        /// </param>
        /// <returns>
        ///     <see langword="true"/> if <paramref name="fileSystemInfo"/> exists;
        ///     <see langword="false"/> otherwise.
        /// </returns>
        public bool AssertExist(FileSystemInfo fileSystemInfo, string message = null)
        {
            if (fileSystemInfo.Exists)
                return true;
            else
            {
                Log.LogError(message ?? $"'{fileSystemInfo}' does not exist.");
                return false;
            }
        }
    }
}
