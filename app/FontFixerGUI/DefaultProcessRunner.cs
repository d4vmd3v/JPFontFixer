using System.Diagnostics;
using System.Threading.Tasks;

namespace FontFixerGUI
{
    public class DefaultProcessRunner : IProcessRunner
    {
        public async Task<(string Output, string Error)> RunAsync(ProcessStartInfo startInfo)
        {
            using (var process = Process.Start(startInfo))
            {
                if (process == null)
                    return (string.Empty, "Failed to start process");

                string output = await process.StandardOutput.ReadToEndAsync();
                string error = await process.StandardError.ReadToEndAsync();

                process.WaitForExit();

                return (output, error);
            }
        }
    }
}
