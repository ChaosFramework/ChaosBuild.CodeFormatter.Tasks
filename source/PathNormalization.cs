namespace ChaosBuild.CodeFormatter.Tasks
{
    static class PathNormalization
    {
        /// <summary>
        ///     Transforms a relative path so that representations
        ///     of the same path returned by git and msbuild match.
        /// </summary>
        /// <param name="path"> The path to be normalized. </param>
        /// <returns> The normalized path. </returns>
        public static string NormalizeRelative(string path) => path.Replace('\\', '/').ToLower();
    }
}
