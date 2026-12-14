using System;
using System.IO;
using System.Runtime.InteropServices;
using Avalonia.Platform;

namespace GeoQuest.Services;

/// <summary>
/// Gives the Dock the GeoQuest icon when the game runs on macOS outside an app bundle,
/// as it does under <c>dotnet run</c> or an IDE. macOS takes a Dock icon only from a
/// bundle's .icns or from the running app itself, and it never shows a window's icon,
/// so without this a development run shows the generic executable icon. A bundled
/// release is left alone: its .icns is already the icon, with the proper Dock margin.
/// </summary>
internal static class MacDockIcon
{
    private const string IconUri = "avares://GeoQuest/Assets/AppIcon/geoquest.png";
    private const string ObjC = "/usr/lib/libobjc.A.dylib";

    [DllImport(ObjC)] private static extern IntPtr objc_getClass(string name);
    [DllImport(ObjC)] private static extern IntPtr sel_registerName(string name);
    [DllImport(ObjC, EntryPoint = "objc_msgSend")] private static extern IntPtr Send(IntPtr target, IntPtr selector);
    [DllImport(ObjC, EntryPoint = "objc_msgSend")] private static extern IntPtr Send(IntPtr target, IntPtr selector, IntPtr arg);
    [DllImport(ObjC, EntryPoint = "objc_msgSend")] private static extern IntPtr Send(IntPtr target, IntPtr selector, IntPtr arg, nuint length);

    /// <summary>Call on the UI thread once Avalonia is up. Every failure is silent.</summary>
    public static void Apply()
    {
        if (!OperatingSystem.IsMacOS() || AppContext.BaseDirectory.Contains(".app/Contents/MacOS"))
            return;

        var buffer = IntPtr.Zero;
        try
        {
            using var stream = AssetLoader.Open(new Uri(IconUri));
            using var copy = new MemoryStream();
            stream.CopyTo(copy);
            var png = copy.ToArray();

            buffer = Marshal.AllocHGlobal(png.Length);
            Marshal.Copy(png, 0, buffer, png.Length);

            // [NSApp setApplicationIconImage:[[NSImage alloc] initWithData:[NSData dataWithBytes:length:]]]
            var data = Send(objc_getClass("NSData"), sel_registerName("dataWithBytes:length:"), buffer, (nuint)png.Length);
            var image = Send(Send(objc_getClass("NSImage"), sel_registerName("alloc")), sel_registerName("initWithData:"), data);
            var app = Send(objc_getClass("NSApplication"), sel_registerName("sharedApplication"));
            Send(app, sel_registerName("setApplicationIconImage:"), image);
        }
        catch (Exception)
        {
            // A missing icon is cosmetic; the game carries on.
        }
        finally
        {
            if (buffer != IntPtr.Zero)
                Marshal.FreeHGlobal(buffer);
        }
    }
}
