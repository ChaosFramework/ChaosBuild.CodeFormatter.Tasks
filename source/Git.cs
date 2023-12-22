using ChaosBuild.Util;
using Microsoft.Build.Framework;
using Microsoft.Build.Utilities;
using System.IO;
using SysCol = System.Collections.Generic;

namespace ChaosBuild.CodeFormatter.Tasks
{
    /// <summary> Provides various functionality interacting with git repositories. </summary>
    static class Git
    {
        const string GIT_CMD = "git";

        const string GIT_ARG_GET_TRACKED_CHANGES = "diff --name-only HEAD";
        const string GIT_ARG_GET_UNTRACKED_CHANGES = "ls-files --others --exclude-standard";

        const string GIT_ARG_GET_REPOSITORY_ROOT = "rev-parse --show-toplevel";

        /// <summary> Retrieve a list of files that have uncommited changes and are not exluded by .gitignore. </summary>
        /// <param name="log"> A <see cref="TaskLoggingHelper"/> used to log output and errors. </param>
        /// <param name="repositoryRootDir"> The root directory of the git repository in question. </param>
        /// <param name="files">
        ///     An enumerable containing the relative paths to all changed files if successful;
        ///     <see langword="null"/> otherwise.
        /// </param>
        /// <returns>
        ///     <see langword="true"/> if the query was successful;
        ///     <see langword="false"/> otherwise.
        /// </returns>
        public static bool CollectModifiedFiles(
            TaskLoggingHelper log,
            DirectoryInfo repositoryRootDir,
            out SysCol.HashSet<string> files
            )
        {
            log.LogMessage(MessageImportance.High, $"  Running '{GIT_CMD} {GIT_ARG_GET_TRACKED_CHANGES}'");
            ProcessHelper pTracked = new ProcessHelper(GIT_CMD, GIT_ARG_GET_TRACKED_CHANGES, repositoryRootDir.FullName);
            ProcessHelper.Result resultTracked = pTracked.Run();
            LogProcessOutput(log, resultTracked);
            if (resultTracked.exitCode != 0)
            {
                files = null;
                return false;
            }

            log.LogMessage(MessageImportance.High, $"  Running '{GIT_CMD} {GIT_ARG_GET_UNTRACKED_CHANGES}'");
            ProcessHelper pUntracked = new ProcessHelper(GIT_CMD, GIT_ARG_GET_UNTRACKED_CHANGES, repositoryRootDir.FullName);
            ProcessHelper.Result resultUntracked = pUntracked.Run();
            LogProcessOutput(log, resultUntracked);
            if (resultUntracked.exitCode != 0)
            {
                files = null;
                return false;
            }

            files = new SysCol.HashSet<string>();
            foreach (ProcessHelper.Result processResult in new[] { resultTracked, resultUntracked })
                foreach (string line in processResult.stdOut.Split('\n'))
                {
                    string file = line.Trim();
                    if (file.Length > 0)
                        files.Add(PathNormalization.NormalizeRelative(file));
                }

            return true;
        }

        /// <summary> Retrieve the root of a git repository. </summary>
        /// <param name="log"> A <see cref="TaskLoggingHelper"/> used to log output and errors. </param>
        /// <param name="currentDir"> Any directory within the repository to run the git command in. </param>
        /// <param name="repositoryRoot">
        ///     The root directory of the git repository, if successful;
        ///     <see langword="null"/> otherwise.
        /// </param>
        /// <returns>
        ///     <see langword="true"/> if retrieving the root was successful;
        ///     <see langword="false"/> otherwise.
        /// </returns>
        public static bool GetRepositoryRoot(TaskLoggingHelper log, DirectoryInfo currentDir, out DirectoryInfo repositoryRoot)
        {
            log.LogMessage(MessageImportance.High, $"  Running '{GIT_CMD} {GIT_ARG_GET_REPOSITORY_ROOT}'");
            ProcessHelper process = new ProcessHelper(GIT_CMD, GIT_ARG_GET_REPOSITORY_ROOT, currentDir.FullName);
            ProcessHelper.Result result = process.Run();
            LogProcessOutput(log, result);
            if (result.exitCode != 0 || !string.IsNullOrEmpty(result.stdErr))
            {
                repositoryRoot = null;
                return false;
            }

            repositoryRoot = new DirectoryInfo(result.stdOut);

            if (repositoryRoot.Exists)
                return true;
            else
            {
                log.LogError("Something went terribly wrong.");
                repositoryRoot = null;
                return false;
            }
        }

        static void LogProcessOutput(TaskLoggingHelper log, ProcessHelper.Result result)
        {
            if (result.stdOut.Length > 0)
                foreach (string line in result.stdOut.Split('\n'))
                    log.LogMessage(MessageImportance.High, "    [OUT] " + line);

            if (result.stdErr.Length > 0)
                foreach (string line in result.stdErr.Split('\n'))
                    log.LogMessage(MessageImportance.High, "    [ERR] " + line);
        }
    }
}
