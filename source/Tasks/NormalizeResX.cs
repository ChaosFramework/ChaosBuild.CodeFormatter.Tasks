using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using System.Xml.XPath;
using Microsoft.Build.Framework;
using Microsoft.Build.Utilities;

namespace ChaosBuild.CodeFormatter.Tasks.Tasks
{
    /// <summary>
    ///     Creates a new .resx file from an input .resx file, fixing resource path capitalization.
    ///     Only processes resource files within the project directory.
    /// </summary>
    public class NormalizeResX : Task
    {
        const char URI_ELEMENT_SEPARATOR = '/';
        const string RESX_DIR_SEPARATOR = @"\";

        static readonly char[] DIR_SEPARATORS = new[] { '\\', '/' };

        static readonly Regex DIR_SEPARATOR_REGEX = new Regex(@"[\\/]+", RegexOptions.Compiled);

        static string ToResX(string path)
            => DIR_SEPARATOR_REGEX.Replace(path, RESX_DIR_SEPARATOR);

        static string RelativeTo(DirectoryInfo reference, FileInfo file)
        {
            string baseDir = reference.FullName.TrimEnd(DIR_SEPARATORS) + URI_ELEMENT_SEPARATOR;

            Uri baseUri = new Uri(baseDir, UriKind.Absolute);
            Uri fileUri = new Uri(file.FullName, UriKind.Absolute);

            string relative = baseUri.MakeRelativeUri(fileUri).ToString();
            return Uri.UnescapeDataString(relative).Replace(URI_ELEMENT_SEPARATOR, Path.DirectorySeparatorChar);
        }

        /// <summary> The absolute project directory. </summary>
        [Required]
        public string ProjectDir { get; set; }

        /// <summary> The path to the source .resx file, relative to <see cref="ProjectDir"/>. </summary>
        [Required]
        public string ResXIn { get; set; }

        /// <summary> The path to the target .resx file, relative to <see cref="ProjectDir"/>. </summary>
        [Required]
        public string ResXOut { get; set; }

        public override bool Execute()
        {
            DirectoryInfo projectDir = new DirectoryInfo(ProjectDir);
            if (!projectDir.Exists)
            {
                Log.LogError($"Project directory '{projectDir}' doesn't exist!");
                return false;
            }

            FileInfo resXIn = new FileInfo(Path.Combine(projectDir.FullName, ResXIn));
            if (!resXIn.Exists)
            {
                Log.LogError($"ResX file '{resXIn}' doesn't exist!");
                return false;
            }

            XDocument doc = XDocument.Load(resXIn.FullName, LoadOptions.PreserveWhitespace);
            foreach (XElement resource in doc.XPathSelectElements("/root/data/value"))
            {
                string value = resource.Value?.Trim();
                if (string.IsNullOrWhiteSpace(value))
                    continue;

                int pathEnd = value.IndexOf(';');
                string path = value.Substring(0, pathEnd);

                string normalized = FixCapitalization(projectDir, resXIn, path);
                if (normalized != null)
                    resource.Value = $"{normalized}{value.Substring(pathEnd)}";
            }

            FileInfo resXOut = new FileInfo(Path.Combine(projectDir.FullName, ResXOut));
            resXOut.Directory.Create();
            doc.Save(resXOut.FullName);
            return true;
        }

        string FixCapitalization(DirectoryInfo projectDir, FileInfo resXIn, string resource)
        {
            try
            {
                string absoluteResourcePath = Path.GetFullPath(
                    Path.Combine(
                        resXIn.Directory.FullName,
                        DIR_SEPARATOR_REGEX.Replace(resource, Path.DirectorySeparatorChar.ToString())
                        )
                    );

                if (string.IsNullOrEmpty(absoluteResourcePath))
                    return null;

                if (!absoluteResourcePath.StartsWith(projectDir.FullName))
                    return null;

                string relativeToProject = absoluteResourcePath.Substring(projectDir.FullName.Length);
                string[] segments = DIR_SEPARATOR_REGEX.Split(relativeToProject);
                if (segments.Length <= 0)
                    return null;

                string current = projectDir.FullName;
                for (int i = 0; i < segments.Length; ++i)
                {
                    bool isResourceFile = i == segments.Length - 1;

                    if (!Directory.Exists(current) && !isResourceFile)
                        return null;

                    if (isResourceFile)
                    {
                        IEnumerable<string> entries = Directory.EnumerateFileSystemEntries(current);
                        string file = entries.SingleOrDefault(
                            f => File.Exists(f)
                              && string.Equals(Path.GetFileName(f), segments[i], StringComparison.OrdinalIgnoreCase)
                            );

                        if (file == null)
                            return null;

                        current = file;
                    }
                    else
                    {
                        IEnumerable<string> entries = Directory.EnumerateFileSystemEntries(current);
                        string dir = entries.SingleOrDefault(
                            d => Directory.Exists(d)
                              && string.Equals(Path.GetFileName(d), segments[i], StringComparison.OrdinalIgnoreCase)
                              );

                        if (dir == null)
                            return null;

                        current = dir;
                    }
                }

                DirectoryInfo newResXDir = new FileInfo($"{projectDir}{Path.DirectorySeparatorChar}{ResXOut}").Directory;
                string relativeFixed = RelativeTo(newResXDir, new FileInfo(current));
                return ToResX(relativeFixed);
            }
            catch (Exception ex)
            {
                Log.LogWarning($"Couldn't process resource '{resource}' ({ex.Message})");
                return null;
            }
        }
    }
}
