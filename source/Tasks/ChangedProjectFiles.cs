using ChaosBuild.Solution;
using ChaosBuild.Solution.Projects;
using ChaosBuild.Solution.Solutions;
using Microsoft.Build.Framework;
using System.IO;
using System.Linq;
using SysCol = System.Collections.Generic;

namespace ChaosBuild.CodeFormatter.Tasks.Tasks
{
    /// <summary>
    ///     This task applies the <see cref="ChaosBuild.CodeFormatter.RuleSets.Default"/> ruleset to all
    ///     files with uncommitted changes referenced by the given project that are not excluded by .gitignore.
    /// </summary>
    /// <remarks>
    ///     Only processing the changed files drastically improves build time as opposed to processing
    ///     all files referenced by the project and has the same effect, provided that the last committed HEAD
    ///     already complies to all specified rules.
    ///
    ///     Should the last committed HEAD not satisfy all code formatting rules, you can run the
    ///     ChaosBuild.CodeFormatter.Standalone tool to process all necessary files.
    /// </remarks>
    public class ChangedProjectFiles : CodeFormatTask
    {
        // This is a property used by MSBuild. MSBuild properties are usually written in PascalCase.
#pragma warning disable ChaosCC0102
        /// <summary>
        ///     The path to the project file to be processed.
        /// </summary>
        /// <remarks>
        ///     Passed to the <see cref="FileInfo(string)"/> constructor and therefore can be
        ///     any representation of the file's path supported by <see cref="FileInfo"/>.
        /// </remarks>
        [Required]
        public string ProjectPath { get; set; }
#pragma warning restore ChaosCC0102

        /// <inheritdoc/>
        protected override DirectoryInfo GetRoot() => new FileInfo(ProjectPath).Directory;

        /// <inheritdoc/>
        protected override SysCol.IEnumerable<string> GetFilesToProcess(DirectoryInfo relativeTo)
        {
            FileInfo projectFile = new FileInfo(ProjectPath);
            if (!AssertExist(projectFile, "Project file does not exist."))
                return null;

            DirectoryInfo repositoryRoot;
            if (!Git.GetRepositoryRoot(Log, projectFile.Directory, out repositoryRoot))
            {
                Log.LogError("Project is not within a git repository.");
                return null;
            }

            SysCol.HashSet<string> modified;
            if (!Git.CollectModifiedFiles(Log, repositoryRoot, out modified))
            {
                Log.LogError("Git command has failed.");
                return null;
            }

            FakeSolution solution = FakeSolution.WithCSharpProject(projectFile);
            CSharpProject project = solution.projects.OfType<CSharpProject>().First();

            return Enumerable.Concat(
                   new[] { $"./{project.fileInfo.Name}" },
                   from include in project.EnumerateIncludedFiles()
                   let includeFullPath = PathUtil.GetAbsolute(project.fileInfo.Directory, include)
                   where new FileInfo(includeFullPath).Exists
                   where PathUtil.IsInside(project.fileInfo.Directory, includeFullPath)
                   where IsFileChanged(repositoryRoot, modified, includeFullPath)
                   select include
                   );
        }

        /// <summary> Check whether a specific file has uncommited changes. </summary>
        /// <param name="repositoryRoot">
        ///     The root directory of the repository the project lies in.
        /// </param>
        /// <param name="changedFiles">
        ///     A list of files that differ from HEAD.
        ///     Relative to <paramref name="repositoryRoot"/>.
        /// </param>
        /// <param name="includeFullPath">
        ///     The file's absolute path.
        /// </param>
        /// <returns>
        ///     <see langword="true"/> if the file has uncommited changes;
        ///     <see langword="false"/> otherwise.
        /// </returns>
        bool IsFileChanged(
            DirectoryInfo repositoryRoot,
            SysCol.HashSet<string> changedFiles,
            string includeFullPath
            )
        {
            FileInfo includedFile = new FileInfo(includeFullPath);

            if (!AssertExist(includedFile, "File does not exist!"))
                return false;

            return changedFiles.Contains(
               PathNormalization.NormalizeRelative(
                   PathUtil.GetRelativePath(
                       repositoryRoot.FullName,
                       includedFile.FullName
                       )));
        }
    }
}
