using Doomer.Services;

namespace Doomer.Tests
{
    public class ErrorLogTests : IDisposable
    {
        private static readonly Version Version = new(1, 2, 3);
        private static readonly DateTime When = new(2026, 12, 29, 10, 30, 0);

        private readonly string _folder = Directory.CreateTempSubdirectory("Doomer log ").FullName;

        private string FilePath => Path.Combine(_folder, "logs", "errors.log");

        public void Dispose() => Directory.Delete(_folder, recursive: true);

        private static Exception Thrown(string message)
        {
            try
            {
                throw new InvalidOperationException(message, new IOException("the cause"));
            }
            catch (InvalidOperationException ex)
            {
                return ex;
            }
        }

        [Fact]
        public void TryWrite_AddsEachErrorWithItsDetails()
        {
            var log = new ErrorLog(FilePath);

            Assert.True(log.TryWrite(Thrown("first"), Version, When));
            Assert.True(log.TryWrite(Thrown("second"), Version, When));

            var text = File.ReadAllText(FilePath);
            Assert.StartsWith("[2026-12-29 10:30:00] Doomer 1.2.3, ", text);
            Assert.Contains("the cause", text);
            Assert.Contains(nameof(Thrown), text);
            Assert.True(text.IndexOf("first") < text.IndexOf("second"));
        }

        [Fact]
        public void TryWrite_StartsANewFile_WhenItsFull()
        {
            var log = new ErrorLog(FilePath, maxBytes: 1);

            foreach (var message in new[] { "first", "second", "third" })
                Assert.True(log.TryWrite(Thrown(message), Version, When));

            Assert.Contains("third", File.ReadAllText(FilePath));
            Assert.DoesNotContain("second", File.ReadAllText(FilePath));
            Assert.Contains("second", File.ReadAllText(log.OldFilePath));
            Assert.Equal(2, Directory.GetFiles(Path.GetDirectoryName(FilePath)!).Length);
        }

        [Fact]
        public void TryWrite_ReturnsFalse_WhenItCantBeWritten()
        {
            // A folder where the file should be.
            Directory.CreateDirectory(FilePath);

            Assert.False(new ErrorLog(FilePath).TryWrite(Thrown("lost"), Version, When));
        }
    }
}
