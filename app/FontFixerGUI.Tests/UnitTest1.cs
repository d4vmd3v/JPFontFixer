using System;
using System.Diagnostics;
using System.Threading.Tasks;
using Xunit;
using FontFixerGUI;
using System.IO;

namespace FontFixerGUI.Tests
{
    public class ThrowingProcessRunner : IProcessRunner
    {
        public Task<(string Output, string Error)> RunAsync(ProcessStartInfo startInfo)
        {
            throw new Exception("Simulated test exception");
        }
    }

    public class Form1Tests : IDisposable
    {
        private string scriptPath;
        private string scriptDir;

        public Form1Tests()
        {
            var baseDir = AppDomain.CurrentDomain.BaseDirectory;
            scriptDir = Path.Combine(baseDir, "scripts");
            Directory.CreateDirectory(scriptDir);
            scriptPath = Path.Combine(scriptDir, "test.ps1");
            File.WriteAllText(scriptPath, "echo test");
        }

        public void Dispose()
        {
            if (File.Exists(scriptPath))
                File.Delete(scriptPath);
        }

        [Fact]
        public async Task RunScript_WhenExceptionThrown_LogsExceptionAndSetsErrorStatus()
        {
            // Arrange
            using var form = new Form1();
            form.ProcessRunner = new ThrowingProcessRunner();

            // Act
            await form.RunScript("test.ps1");

            // Assert
            Assert.Contains("Exception: Simulated test exception", form.logBox.Text);
            Assert.Contains("Error ❌", form.statusLabel.Text);
            Assert.True(form.installBtn.Enabled);
            Assert.True(form.revertBtn.Enabled);
        }
    }
}
