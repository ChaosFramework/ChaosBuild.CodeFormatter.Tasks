using Microsoft.Build.Framework;
using System.IO;
using SysCol = System.Collections.Generic;

namespace ChaosBuild.CodeFormatter.Tasks.Tasks
{
    /// <summary>
    ///     This task applies the <see cref="ChaosBuild.CodeFormatter.RuleSets.Default"/> ruleset to all
    ///     files with uncommited changes in the given git repository that are not excluded by .gitignore.
    /// </summary>
    /// <remarks>
    ///     Only processing the changed files drastically improves build time as opposed to processing
    ///     all files in the repository and has the same effect, provided that the last committed HEAD
    ///     already complies to all specified rules.
    ///
    ///     Should the last committed HEAD not satisfy all code formatting rules, you can run the
    ///     ChaosBuild.CodeFormatter.Standalone tool to process all necessary files.
    /// </remarks>
    public class ChangedRepositoryFiles : CodeFormatTask
    {
        // This is a property used by MSBuild. MSBuild properties are usually written in PascalCase.
#pragma warning disable ChaosCC0102
        /// <summary>
        ///     The root directory of the git repository containing the files to be processed.
        /// </summary>
        /// <remarks>
        ///     Passed to the <see cref="DirectoryInfo(string)"/> constructor and therefore can be
        ///     any representation of the directory's path supported by <see cref="DirectoryInfo"/>.
        /// </remarks>
        [Required]
        public string RepositoryRootDir { get; set; }
#pragma warning restore ChaosCC0102

        /// <inheritdoc/>
        protected override DirectoryInfo GetRoot() => new DirectoryInfo(RepositoryRootDir);

        /// <inheritdoc/>
        protected override SysCol.IEnumerable<string> GetFilesToProcess(DirectoryInfo relativeTo)
        {
            DirectoryInfo gitDir = new DirectoryInfo(relativeTo.FullName + "\\.git");
            if (!gitDir.Exists)
            {
                Log.LogError("Provided root is not a git repository.");
                return null;
            }

            SysCol.HashSet<string> files;
            if (Git.CollectModifiedFiles(Log, relativeTo, out files))
                return files;
            else
            {
                Log.LogError("Git command has failed.");
                return null;
            }
        }
    }
}
