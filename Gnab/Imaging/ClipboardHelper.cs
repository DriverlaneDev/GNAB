using System.Runtime.InteropServices;

namespace Gnab.Imaging;

public static class ClipboardHelper
{
    public static bool TrySetImage(Image image)
    {
        var data = new DataObject();
        data.SetImage(image);
        return TrySet(data);
    }

    public static bool TrySetText(string text)
    {
        var data = new DataObject();
        data.SetText(text);
        return TrySet(data);
    }

    private static bool TrySet(DataObject data)
    {
        // A zero DWORD in this format tells Windows not to sync the item to the user's other devices
        // through Microsoft's cloud clipboard. Local clipboard history (Win+V) is unaffected.
        data.SetData("CanUploadToCloudClipboard", new MemoryStream(BitConverter.GetBytes(0)));

        try
        {
            // The clipboard throws transiently while another app has it open, hence the retries.
            Clipboard.SetDataObject(data, copy: true, retryTimes: 5, retryDelay: 75);
            return true;
        }
        catch (ExternalException)
        {
            return false;
        }
    }
}
