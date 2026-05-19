using System.Diagnostics;
using System.Threading.Tasks;

namespace FontFixerGUI
{
    public interface IProcessRunner
    {
        Task<(string Output, string Error)> RunAsync(ProcessStartInfo startInfo);
    }
}
