using Microsoft.Build.Framework;
using Microsoft.Build.Utilities;

namespace ChaosBuild.CodeFormatter.Tasks
{
    /// <summary> A <see cref="Logger"/> that logs to the provided <see cref="TaskLoggingHelper"/>. </summary>
    class TaskLogger : Logger
    {
        /// <summary> The underlying <see cref="TaskLoggingHelper"/>. </summary>
        public readonly TaskLoggingHelper log;

        /// <summary> Creates a <see cref="TaskLogger"/> working on the provided <see cref="TaskLoggingHelper"/>. </summary>
        /// <param name="log"> The <see cref="TaskLoggingHelper"/> to be logged to. </param>
        public TaskLogger(TaskLoggingHelper log)
        {
            this.log = log;
        }

        void Logger.LogLine(string line)
            => log.LogMessage(MessageImportance.High, "    " + line);
    }
}
