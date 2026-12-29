using Microsoft.VisualBasic.FileIO;

namespace Doomer.Services
{
    public static class RecycleBin
    {
        // Deletes a file so it can still be restored. Windows deletes it for good on a drive without a Recycle Bin, like
        // a network one. Throws when it can't be deleted.
        public static void Delete(string path) =>
            FileSystem.DeleteFile(path, UIOption.OnlyErrorDialogs, RecycleOption.SendToRecycleBin, UICancelOption.ThrowException);
    }
}
