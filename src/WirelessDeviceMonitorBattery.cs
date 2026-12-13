using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;
using Microsoft.Win32.SafeHandles;
using System.Reflection;

[assembly: AssemblyTitle("Wireless Device Monitor Battery")]
[assembly: AssemblyProduct("Wireless Device Monitor Battery")]
[assembly: AssemblyDescription("Battery level of your Bluetooth devices on the Windows taskbar")]
[assembly: AssemblyVersion("1.2.0.0")]
[assembly: AssemblyFileVersion("1.2.0.0")]

static class Native
{
    [StructLayout(LayoutKind.Sequential)] public struct DEVPROPKEY { public Guid fmtid; public uint pid; }
    [StructLayout(LayoutKind.Sequential)] public struct POINT { public int x, y; }
    [StructLayout(LayoutKind.Sequential)] public struct SIZE { public int cx, cy; }
    [StructLayout(LayoutKind.Sequential)] public struct RECT { public int left, top, right, bottom; }
    [StructLayout(LayoutKind.Sequential)] public struct BLEND { public byte op, flags, alpha, format; }

    [DllImport("cfgmgr32.dll", CharSet = CharSet.Unicode)] public static extern int CM_Get_Device_ID_List_SizeW(out uint len, string filter, uint flags);
    [DllImport("cfgmgr32.dll", CharSet = CharSet.Unicode)] public static extern int CM_Get_Device_ID_ListW(string filter, byte[] buffer, uint len, uint flags);
    [DllImport("cfgmgr32.dll", CharSet = CharSet.Unicode)] public static extern int CM_Locate_DevNodeW(out uint devInst, string id, uint flags);
    [DllImport("cfgmgr32.dll", CharSet = CharSet.Unicode)] public static extern int CM_Get_DevNode_PropertyW(uint devInst, ref DEVPROPKEY key, out uint type, byte[] buf, ref uint size, uint flags);

    [DllImport("kernel32.dll")] public static extern bool SetProcessWorkingSetSize(IntPtr p, IntPtr min, IntPtr max);
    [DllImport("kernel32.dll")] public static extern IntPtr GetCurrentProcess();
    [DllImport("user32.dll")] public static extern bool SetProcessDPIAware();
    [DllImport("user32.dll")] static extern bool SetProcessDpiAwarenessContext(IntPtr ctx);
    // Per-Monitor V2 (Windows 10 1703+): coordenadas en pixeles fisicos en TODOS los monitores aunque tengan distinto
    // escalado. Con la consciencia "de sistema" Windows virtualiza los monitores con otro DPI y el widget se descoloca.
    public static void EnableDpiAwareness()
    {
        try { if (SetProcessDpiAwarenessContext((IntPtr)(-4))) return; } catch { }
        SetProcessDPIAware();
    }
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern IntPtr FindWindow(string cls, string title);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern IntPtr FindWindowEx(IntPtr parent, IntPtr after, string cls, string title);
    [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr h, out RECT r);
    [DllImport("user32.dll")] public static extern bool IsWindow(IntPtr h);
    [DllImport("user32.dll")] public static extern bool IsWindowVisible(IntPtr h);
    [DllImport("user32.dll")] public static extern bool SetWindowPos(IntPtr h, IntPtr after, int x, int y, int cx, int cy, uint flags);
    [DllImport("user32.dll")] public static extern IntPtr GetWindow(IntPtr h, uint cmd);
    [DllImport("user32.dll")] public static extern IntPtr SetParent(IntPtr child, IntPtr parent);
    [DllImport("user32.dll")] public static extern IntPtr GetParent(IntPtr h);
    [DllImport("user32.dll")] public static extern int GetWindowLong(IntPtr h, int i);
    [DllImport("user32.dll")] public static extern int SetWindowLong(IntPtr h, int i, int v);
    [DllImport("user32.dll")] public static extern IntPtr GetDC(IntPtr h);
    [DllImport("user32.dll")] public static extern int ReleaseDC(IntPtr h, IntPtr dc);
    [DllImport("user32.dll")] public static extern bool UpdateLayeredWindow(IntPtr h, IntPtr dst, ref POINT pdst, ref SIZE psize, IntPtr src, ref POINT psrc, int key, ref BLEND blend, int flags);
    [DllImport("user32.dll", EntryPoint = "UpdateLayeredWindow")] public static extern bool MoveLayered(IntPtr h, IntPtr dst, ref POINT pdst, IntPtr psize, IntPtr src, IntPtr psrc, int key, IntPtr blend, int flags);
    [DllImport("gdi32.dll")] public static extern IntPtr CreateCompatibleDC(IntPtr dc);
    [DllImport("gdi32.dll")] public static extern IntPtr SelectObject(IntPtr dc, IntPtr obj);
    [DllImport("gdi32.dll")] public static extern bool DeleteObject(IntPtr obj);
    [DllImport("gdi32.dll")] public static extern bool DeleteDC(IntPtr dc);
}

// posicion real de los iconos de la bandeja en Windows 11 (UI Automation por COM). Solo se ejecuta en el proceso
// auxiliar "--probe" (ver StartProbe): cargar UI Automation costaria decenas de MB al widget, y ademas el widget
// es hijo de la barra, asi que recorrer su arbol UIA desde su propio hilo de interfaz se bloquearia.
static class TrayProbe
{
    [ComImport, Guid("ff48dba4-60ef-4201-aa87-54103eef594e")] class CUIAutomation { }

    [ComImport, Guid("352ffba8-0973-437c-a61f-f64cafd81df9"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface ICondition { }

    [ComImport, Guid("14314595-b4bc-4055-95f2-58f2e42c9855"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IElementArray
    {
        int get_Length();
        IElement GetElement(int index);
    }

    [StructLayout(LayoutKind.Sequential)] struct Box { public int left, top, right, bottom; }

    [ComImport, Guid("d22108aa-8ac5-49a5-837b-37bbb3d7591e"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IElement
    {
    void M3();
    void M4();
    void M5();
        IElementArray FindAll(int scope, ICondition cond);   // 6
    void M7();
    void M8();
    void M9();
    void M10();
    void M11();
    void M12();
    void M13();
    void M14();
    void M15();
    void M16();
    void M17();
    void M18();
    void M19();
    void M20();
    void M21();
    void M22();
    void M23();
    void M24();
    void M25();
    void M26();
    void M27();
    void M28();
    void M29();
    void M30();
    void M31();
    void M32();
    void M33();
    void M34();
    void M35();
    void M36();
    void M37();
    void M38();
    void M39();
    void M40();
    void M41();
    void M42();
        Box get_CurrentBoundingRectangle();                  // 43
    }

    [ComImport, Guid("30cbe57d-d9d0-452a-ab13-7ac5ac4825ee"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IAutomation
    {
    void M3();
    void M4();
    void M5();
        IElement ElementFromHandle(IntPtr hwnd);             // 6
    void M7();
    void M8();
    void M9();
    void M10();
    void M11();
    void M12();
    void M13();
    void M14();
    void M15();
    void M16();
    void M17();
    void M18();
    void M19();
    void M20();
    void M21();
    void M22();
        ICondition CreatePropertyCondition(int propertyId, [MarshalAs(UnmanagedType.Struct)] object value);   // 23
    void M24();
    void M25();
    void M26();
    void M27();
        ICondition CreateOrCondition(ICondition a, ICondition b);   // 28
    }

    // borde izquierdo del primer icono de la bandeja (px de pantalla), o int.MinValue si aun no esta cargada
    public static int Left(IntPtr tray, int minX)
    {
        IAutomation ui = null; IElement root = null; ICondition c1 = null, c2 = null, or = null; IElementArray arr = null;
        try
        {
            ui = (IAutomation)new CUIAutomation();
            root = ui.ElementFromHandle(tray);
            c1 = ui.CreatePropertyCondition(30011, "SystemTrayIcon");   // UIA_AutomationIdPropertyId
            c2 = ui.CreatePropertyCondition(30011, "NotifyItemIcon");
            or = ui.CreateOrCondition(c1, c2);
            arr = root.FindAll(4, or);                                  // TreeScope_Descendants
            int left = int.MaxValue, n = 0, count = arr.get_Length();
            for (int i = 0; i < count; i++)
            {
                IElement e = arr.GetElement(i);
                try
                {
                    Box r = e.get_CurrentBoundingRectangle();
                    if (r.right <= r.left || r.left < minX) continue;
                    n++;
                    if (r.left < left) left = r.left;
                }
                finally { Marshal.ReleaseComObject(e); }
            }
            return n >= 3 ? left : int.MinValue;   // bandeja aun sin cargar (faltan reloj, red, etc.)
        }
        finally
        {
            foreach (object o in new object[] { arr, or, c2, c1, root, ui }) if (o != null) Marshal.ReleaseComObject(o);
        }
    }
}

// mandos de PlayStation (DualShock 4 / DualSense) por USB o Bluetooth: Windows no publica su bateria como propiedad
// del dispositivo, asi que se lee del propio informe de entrada HID. Los mandos Xbox se leen por XInput.
static class Pads
{
    [StructLayout(LayoutKind.Sequential)] struct Attrs { public int Size; public ushort Vid, Pid, Ver; }
    [StructLayout(LayoutKind.Sequential)] struct Caps
    {
        public ushort Usage, UsagePage, InLen, OutLen, FeatLen;
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 27)] public ushort[] Rest;
    }
    [StructLayout(LayoutKind.Sequential)] struct XBattery { public byte Type, Level; }

    [DllImport("hid.dll")] static extern void HidD_GetHidGuid(out Guid g);
    [DllImport("hid.dll")] static extern bool HidD_GetAttributes(SafeFileHandle h, ref Attrs a);
    [DllImport("hid.dll")] static extern bool HidD_GetFeature(SafeFileHandle h, byte[] buf, int len);
    [DllImport("hid.dll")] static extern bool HidD_GetPreparsedData(SafeFileHandle h, out IntPtr p);
    [DllImport("hid.dll")] static extern bool HidD_FreePreparsedData(IntPtr p);
    [DllImport("hid.dll")] static extern int HidP_GetCaps(IntPtr p, out Caps c);
    [DllImport("hid.dll", CharSet = CharSet.Unicode)] static extern bool HidD_GetSerialNumberString(SafeFileHandle h, StringBuilder sb, int bytes);
    [DllImport("cfgmgr32.dll", CharSet = CharSet.Unicode)] static extern int CM_Get_Device_Interface_List_SizeW(out uint len, ref Guid g, string id, uint flags);
    [DllImport("cfgmgr32.dll", CharSet = CharSet.Unicode)] static extern int CM_Get_Device_Interface_ListW(ref Guid g, string id, char[] buf, uint len, uint flags);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    static extern SafeFileHandle CreateFile(string name, uint access, uint share, IntPtr sec, uint disp, uint flags, IntPtr tmpl);
    [DllImport("xinput1_4.dll")] static extern int XInputGetBatteryInformation(int user, byte devType, out XBattery b);

    // PID -> nombre (Sony, VID 054C)
    static string SonyName(int pid)
    {
        switch (pid)
        {
            case 0x05C4: case 0x09CC: case 0x0BA0: return "DualShock 4";
            case 0x0CE6: return "DualSense";
            case 0x0DF2: return "DualSense Edge";
            default: return null;
        }
    }

    static List<string> HidPaths()
    {
        var l = new List<string>();
        Guid g; HidD_GetHidGuid(out g);
        uint len;
        if (CM_Get_Device_Interface_List_SizeW(out len, ref g, null, 0) != 0 || len < 2) return l;
        var buf = new char[len];
        if (CM_Get_Device_Interface_ListW(ref g, null, buf, len, 0) != 0) return l;
        foreach (var s in new string(buf).Split('\0'))
        {
            string low = s.ToLowerInvariant();
            if (low.Contains("vid_054c") || low.Contains("vid&0002054c")) l.Add(s);
        }
        return l;
    }

    // lee un informe de entrada con tiempo limite (el mando envia cientos por segundo mientras esta encendido)
    static int ReadReport(System.IO.FileStream fs, byte[] buf, int ms)
    {
        var ar = fs.BeginRead(buf, 0, buf.Length, null, null);
        if (!ar.AsyncWaitHandle.WaitOne(ms)) return -1;   // quien llama cierra el handle y eso cancela la lectura
        try { return fs.EndRead(ar); } catch { return -1; }
    }

    static SafeFileHandle Open(string path)
    {
        var h = CreateFile(path, 0xC0000000, 3, IntPtr.Zero, 3, 0x40000000, IntPtr.Zero);   // lectura/escritura, compartido, overlapped
        if (!h.IsInvalid) return h;
        h.Dispose();
        return CreateFile(path, 0x80000000, 3, IntPtr.Zero, 3, 0x40000000, IntPtr.Zero);
    }

    // rellena nivel y carga de un mando Sony a partir de su ruta HID; false si no responde (apagado / desconectado)
    public static bool ReadSony(Item it)
    {
        var h = Open(it.Hid);
        if (h.IsInvalid) { h.Dispose(); return false; }
        try
        {
            var a = new Attrs { Size = Marshal.SizeOf(typeof(Attrs)) };
            if (!HidD_GetAttributes(h, ref a) || a.Vid != 0x054C || SonyName(a.Pid) == null) return false;
            IntPtr pp; Caps c;
            if (!HidD_GetPreparsedData(h, out pp)) return false;
            try { if (HidP_GetCaps(pp, out c) != 0x110000) return false; } finally { HidD_FreePreparsedData(pp); }
            bool sense = a.Pid == 0x0CE6 || a.Pid == 0x0DF2;
            bool bt = c.InLen > 64;   // por Bluetooth los informes son mas largos (DS4: 547, DualSense: 78)
            byte want = (byte)(!bt ? 0x01 : sense ? 0x31 : 0x11);
            int off = !bt ? (sense ? 53 : 30) : (sense ? 54 : 32);
            if (it.Name == null)   // antes de leer: cerrar el FileStream cierra tambien el handle
            {
                var sb = new StringBuilder(64);
                string ser = HidD_GetSerialNumberString(h, sb, sb.Capacity * 2) ? sb.ToString() : "";
                it.Mac = System.Text.RegularExpressions.Regex.IsMatch(ser, "^[0-9A-Fa-f]{12}$")
                    ? System.Text.RegularExpressions.Regex.Replace(ser.ToUpperInvariant(), "(..)(?!$)", "$1:") : "—";
                it.Link = bt ? "Bluetooth" : "USB";
                it.Name = SonyName(a.Pid);
            }
            var buf = new byte[c.InLen];
            using (var fs = new System.IO.FileStream(h, System.IO.FileAccess.Read, 1, true))
            {
                bool got = false;
                for (int pass = 0; pass < 2 && !got; pass++)
                {
                    for (int i = 0; i < 6 && !got; i++)
                    {
                        int n = ReadReport(fs, buf, 400);
                        if (n < 0) return false;
                        got = n > off && buf[0] == want;
                    }
                    // por Bluetooth el mando arranca en modo basico (sin bateria); pedir su informe de calibracion
                    // lo pasa al modo completo, igual que hacen Steam o DS4Windows
                    if (!got && bt && pass == 0 && c.FeatLen > 0)
                    {
                        var f = new byte[c.FeatLen]; f[0] = (byte)(sense ? 0x05 : 0x02);
                        HidD_GetFeature(h, f, f.Length);
                    }
                }
                if (!got) return false;
            }
            int st = buf[off], lvl = st & 0x0F;
            if (sense)
            {
                int state = st >> 4;   // 0 descargando, 1 cargando, 2 cargado
                it.Charging = state == 1;
                it.Pct = state == 2 ? 100 : Math.Min(100, lvl * 10 + 5);
            }
            else
            {
                bool cable = (st & 0x10) != 0;   // con cable el nivel va de 0 a 11 (11 = cargado)
                it.Charging = cable && lvl <= 10;
                it.Pct = cable ? Math.Min(100, lvl * 10) : Math.Min(100, lvl * 10 + 5);
            }
            return true;
        }
        catch { return false; }
        finally { h.Dispose(); }
    }

    static readonly int[] XLevel = { 5, 25, 60, 100 };   // XInput solo da 4 niveles: vacio, bajo, medio, lleno

    public static bool ReadXbox(Item it)
    {
        try
        {
            XBattery b;
            if (XInputGetBatteryInformation(it.Pad, 0, out b) != 0) return false;
            if (b.Type == 0 || b.Type == 1 || b.Type == 0xFF) return false;   // desconectado, con cable o desconocido
            it.Pct = XLevel[Math.Min(3, (int)b.Level)];
            it.Charging = false;
            return true;
        }
        catch { return false; }   // sin xinput1_4.dll
    }

    public static List<Item> Read()
    {
        var l = new List<Item>();
        foreach (var path in HidPaths())
        {
            var it = new Item { Hid = path, Kind = 4 };
            if (!ReadSony(it) || l.Exists(x => x.Mac != "—" && x.Mac == it.Mac)) continue;
            l.Add(it);
        }
        for (int i = 0; i < 4; i++)
        {
            var it = new Item { Name = "Xbox Controller", Kind = 4, Pad = i, Mac = "—", Link = "Xbox Wireless" };
            if (ReadXbox(it)) l.Add(it);
        }
        return l;
    }

    // relectura de un mando ya conocido
    public static bool Update(Item it) { return it.Hid != null ? ReadSony(it) : ReadXbox(it); }
}

class Item
{
    public string Name, Id, Mac, Link, Hid;   // Hid: ruta del mando (solo mandos Sony)
    public int Pad = -1;                      // indice XInput (solo mandos Xbox)
    public int Pct, Kind;
    public bool Connected = true, Charging;
}

// una barra de tareas (la del monitor principal o la de un monitor secundario) con su propio widget
class Bar
{
    public IntPtr Tray;
    public Widget Form;
    public IntPtr Bmp = IntPtr.Zero;
    public int Width, Height, LastX = int.MinValue;
    public float Trail;
    public bool Primary, Placed;
    public volatile bool Dead;
    public List<Item> Items = new List<Item>();
    public float[] X0 = new float[0], X1 = new float[0];   // zona de cada dispositivo dentro del bitmap de ESTA barra
    // medicion de la bandeja (solo la barra principal de Windows 11 la necesita, ver TrayLeft)
    public int UiaLeft = int.MinValue, UiaFor = int.MinValue;
    public volatile bool Probing;
    public DateTime AttachTime = DateTime.UtcNow;
}

// panel flotante (ventana independiente, transparente, siempre encima, sin robar foco)
class Panel : Form
{
    public Panel()
    {
        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.Manual;
    }
    protected override bool ShowWithoutActivation { get { return true; } }
    protected override CreateParams CreateParams
    {
        get
        {
            var cp = base.CreateParams;
            cp.ExStyle |= 0x80000 | 0x80 | 0x8 | 0x08000000 | 0x20; // LAYERED | TOOLWINDOW | TOPMOST | NOACTIVATE | TRANSPARENT
            return cp;
        }
    }
}

class Widget : Form
{
    public Widget()
    {
        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.Manual;
    }
    public IntPtr ParentWnd;
    protected override bool ShowWithoutActivation { get { return true; } }
    // convierte la ventana en hija de la barra de tareas (sigue su orden Z, se oculta y aparece con ella)
    public void AttachToParent()
    {
        int st = Native.GetWindowLong(Handle, -16);
        Native.SetWindowLong(Handle, -16, (st & ~unchecked((int)0x80000000)) | 0x40000000 | 0x10000000);
        Native.SetParent(Handle, ParentWnd);
    }
    protected override CreateParams CreateParams
    {
        get
        {
            // ventana hija de la barra de tareas: sigue su orden Z, se oculta y aparece con ella
            var cp = base.CreateParams;
            cp.ExStyle = 0x80000 | 0x80 | 0x08000000; // LAYERED | TOOLWINDOW | NOACTIVATE
            return cp;
        }
    }
}

class App : ApplicationContext
{
    static readonly Native.DEVPROPKEY Battery = new Native.DEVPROPKEY { fmtid = new Guid("104EA319-6EE2-4701-BD47-8DDBF425BBE5"), pid = 2 };
    static readonly Native.DEVPROPKEY FriendlyName = new Native.DEVPROPKEY { fmtid = new Guid("A45C254E-DF1C-4EFD-8020-67D146A850E0"), pid = 14 };
    static readonly Native.DEVPROPKEY DeviceDesc = new Native.DEVPROPKEY { fmtid = new Guid("A45C254E-DF1C-4EFD-8020-67D146A850E0"), pid = 2 };

    readonly List<Bar> bars = new List<Bar>();   // una por barra de tareas (monitor)
    Bar hoverBar;                                // barra sobre la que se muestra el panel
    readonly System.Windows.Forms.Timer timer = new System.Windows.Forms.Timer();
    readonly ContextMenuStrip menu = new ContextMenuStrip();
    List<Item> current = new List<Item>();
    string tipText;
    Panel panel;
    IntPtr panelBmp = IntPtr.Zero;
    int panelW, panelH, panelX, panelY, fadeAlpha;
    readonly System.Windows.Forms.Timer fade = new System.Windows.Forms.Timer();
    DateTime lastRefresh = DateTime.MinValue;
    int ticks;

    // idioma: el de Windows (es -> espanol, resto -> ingles); se puede forzar con  --lang es|en
    static bool ES = System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "es";
    static string T(string es, string en) { return ES ? es : en; }

    [STAThread]
    static void Main(string[] args)
    {
        if (args.Length == 3 && args[0] == "--probe")   // modo auxiliar: imprime el borde izquierdo real de la bandeja
        {
            int minX; long hwnd;
            if (!long.TryParse(args[1], out hwnd) || !int.TryParse(args[2], out minX)) return;
            Native.EnableDpiAwareness();
            try { Console.Out.Write(TrayProbe.Left((IntPtr)hwnd, minX)); } catch { }
            return;
        }
        for (int i = 0; i < args.Length - 1; i++)
            if (args[i] == "--lang") ES = args[i + 1].StartsWith("es", StringComparison.OrdinalIgnoreCase);
        bool created;
        using (var m = new Mutex(true, "WirelessDeviceMonitorBattery_single", out created))
        {
            if (!created) return;
            Native.EnableDpiAwareness();
            System.Runtime.GCSettings.LatencyMode = System.Runtime.GCLatencyMode.Batch;
            Application.EnableVisualStyles();
            try { Application.Run(new App()); }
            catch (Exception ex) { System.IO.File.WriteAllText(System.IO.Path.Combine(System.IO.Path.GetTempPath(), "WirelessDeviceMonitorBattery_error.txt"), ex.ToString()); }
        }
    }

    App()
    {
        timer.Interval = 1000;
        timer.Tick += (s, e) =>
        {
            ticks++;
            CheckHover();
            bool panelOpen = panel != null && !panel.IsDisposed && panel.Visible;
            if (ticks % 300 == 0 || (dirty && !panelOpen)) { dirty = false; Refresh(); }
            else
            {
                Place();
                if (trimPending && !panelOpen) { trimPending = false; Trim(); }   // devolver memoria tras cerrar el panel
                else if (ticks % 120 == 0) Trim();
            }
        };
        timer.Start();
        Refresh();
    }

    // barras de tareas vivas: la principal (Shell_TrayWnd) y las de los monitores secundarios (Shell_SecondaryTrayWnd)
    static List<IntPtr> LiveTrays()
    {
        var l = new List<IntPtr>();
        IntPtr p = Native.FindWindow("Shell_TrayWnd", null);
        if (p != IntPtr.Zero) l.Add(p);
        IntPtr s = IntPtr.Zero;
        while ((s = Native.FindWindowEx(IntPtr.Zero, s, "Shell_SecondaryTrayWnd", null)) != IntPtr.Zero)
            if (Native.IsWindowVisible(s)) l.Add(s);
        return l;
    }

    // devuelve la barra de esa ventana, creando su widget (hijo de la barra de tareas) si hace falta.
    // Un handle nuevo (arranque, reinicio del explorador, monitor conectado) es siempre una barra nueva.
    Bar Attach(IntPtr tray)
    {
        Bar bar = bars.Find(b => b.Tray == tray);
        if (bar != null && bar.Form != null && !bar.Form.IsDisposed) return bar;
        if (bar != null) RemoveBar(bar);
        bar = new Bar { Tray = tray, Primary = tray == Native.FindWindow("Shell_TrayWnd", null) };
        var w = bar.Form = new Widget { ParentWnd = tray };
        w.ContextMenuStrip = menu;
        w.MouseMove += (s, e) =>
        {
            int hit = -1;
            for (int i = 0; i < bar.Items.Count && i < bar.X0.Length; i++) if (e.X >= bar.X0[i] && e.X < bar.X1[i]) hit = i;
            if (hit < 0) { HidePanel(); return; }
            if (bar.Items[hit].Name != tipText || hoverBar != bar) ShowPanel(bar, hit);
        };
        w.MouseLeave += (s, e) => HidePanel();
        w.Show();
        w.AttachToParent();
        bars.Add(bar);
        return bar;
    }

    void RemoveBar(Bar bar)
    {
        bar.Dead = true;
        if (hoverBar == bar) HidePanel();
        bars.Remove(bar);
        if (bar.Form != null) { try { bar.Form.Dispose(); } catch { } }
        if (bar.Bmp != IntPtr.Zero) { Native.DeleteObject(bar.Bmp); bar.Bmp = IntPtr.Zero; }
    }

    void Exit()
    {
        timer.Stop();
        HidePanel();
        if (panel != null) panel.Close();
        foreach (var bar in bars.ToArray()) RemoveBar(bar);
        ExitThread();
    }

    // ---------- lectura de bateria ----------
    static List<string> Ids(string enumerator)
    {
        var list = new List<string>();
        uint len;
        if (Native.CM_Get_Device_ID_List_SizeW(out len, enumerator, 0x101) != 0 || len < 2) return list;
        var buf = new byte[len * 2];
        if (Native.CM_Get_Device_ID_ListW(enumerator, buf, len, 0x101) != 0) return list;
        foreach (var s in Encoding.Unicode.GetString(buf).Split('\0'))
            if (s.Length > 0) list.Add(s);
        return list;
    }

    static byte[] Prop(uint inst, Native.DEVPROPKEY key)
    {
        uint type, size = 0;
        Native.CM_Get_DevNode_PropertyW(inst, ref key, out type, null, ref size, 0);
        if (size == 0) return null;
        var b = new byte[size];
        return Native.CM_Get_DevNode_PropertyW(inst, ref key, out type, b, ref size, 0) == 0 ? b : null;
    }

    static string Str(byte[] b) { return b == null ? null : Encoding.Unicode.GetString(b).TrimEnd('\0'); }

    static readonly Native.DEVPROPKEY IsConnected = new Native.DEVPROPKEY { fmtid = new Guid("83DA6326-97A6-4088-9453-A1923F573B29"), pid = 15 };
    static readonly Native.DEVPROPKEY Charging = new Native.DEVPROPKEY { fmtid = new Guid("104EA319-6EE2-4701-BD47-8DDBF425BBE5"), pid = 3 };
    static readonly Native.DEVPROPKEY Category = new Native.DEVPROPKEY { fmtid = new Guid("78C34FC8-104A-4ACA-9EA4-524D52996E57"), pid = 90 };

    static int KindFromCategory(byte[] b)
    {
        if (b == null) return -1;
        string c = Encoding.Unicode.GetString(b).Replace('\0', ' ').ToLowerInvariant();
        if (c.Contains("mouse")) return 1;
        if (c.Contains("keyboard")) return 2;
        if (c.Contains("headset") || c.Contains("headphone") || c.Contains("audio") || c.Contains("speaker")) return 3;
        if (c.Contains("gam") || c.Contains("joystick")) return 4;
        return -1;
    }

    // MAC "cruda" (12 hex) de un id: BTHENUM\DEV_xxxxxxxxxxxx o BTHENUM\{uuid}_...\7&..&0&xxxxxxxxxxxx_C00000000
    static string RawMac(string id)
    {
        int i = id.IndexOf("DEV_", StringComparison.OrdinalIgnoreCase);
        if (i >= 0 && id.Length >= i + 16) return id.Substring(i + 4, 12).ToUpperInvariant();
        var m = System.Text.RegularExpressions.Regex.Match(id, @"&([0-9A-Fa-f]{12})_C[0-9A-Fa-f]{8}$");
        return m.Success ? m.Groups[1].Value.ToUpperInvariant() : null;
    }

    // Los subnodos de servicio (Hands-Free AG, A2DP...) tienen la bateria pero IsConnected=False;
    // el estado real de conexion esta en el nodo padre DEV_<MAC>.
    static bool? ParentConnected(string id)
    {
        string mac = RawMac(id);
        if (mac == null) return null;
        foreach (var pre in new[] { "BTHENUM", "BTHLE" })
            foreach (var pid in Ids(pre))
            {
                if (pid.IndexOf("DEV_" + mac, StringComparison.OrdinalIgnoreCase) < 0) continue;
                uint pi;
                if (Native.CM_Locate_DevNodeW(out pi, pid, 0) != 0) continue;
                var c = Prop(pi, IsConnected);
                if (c != null && c.Length > 0 && c[0] != 0) return true;
            }
        return false;
    }

    static string MacFromId(string id)
    {
        string m = RawMac(id);
        if (m == null) return "—";
        var sb = new StringBuilder();
        for (int k = 0; k < 12; k += 2) { if (k > 0) sb.Append(':'); sb.Append(m, k, 2); }
        return sb.ToString();
    }

    static int Kind(string name)
    {
        string n = name.ToLowerInvariant();
        if (n.Contains("controller") || n.Contains("gamepad") || n.Contains("mando") || n.Contains("dualshock") || n.Contains("dualsense") || n.Contains("xbox") || n.Contains("joy-con")) return 4;
        if (n.Contains("headset") || n.Contains("headphone") || n.Contains("cascos") || n.Contains("auricular") || n.Contains("buds") || n.Contains("airpods") || n.Contains("arctis") || n.Contains("wh-") || n.Contains("wf-") || n.Contains("earbuds")) return 3;
        if (n.Contains("keyboard") || n.Contains("teclado") || n.Contains("ajazz") || n.Contains("keychron") || n.Contains("bt-1")) return 2;
        if (n.Contains("mouse") || n.Contains("raton") || n.Contains("ratón") || n.Contains("g502") || n.Contains("logi") || n.Contains("mx ")) return 1;
        return 0;
    }

    static bool LightTheme()
    {
        try
        {
            using (var k = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize"))
                return k != null && Convert.ToInt32(k.GetValue("SystemUsesLightTheme", 0)) == 1;
        }
        catch { return false; }
    }

    void Refresh()
    {
        var items = new List<Item>();
        var all = Ids("BTHLE"); all.AddRange(Ids("BTHENUM"));
        foreach (var id in all)
        {
            uint inst;
            if (Native.CM_Locate_DevNodeW(out inst, id, 0) != 0) continue;
            var b = Prop(inst, Battery);
            if (b == null || b.Length < 1 || b[0] > 100) continue;
            string name = Str(Prop(inst, FriendlyName));
            if (string.IsNullOrEmpty(name)) name = Str(Prop(inst, DeviceDesc));
            if (string.IsNullOrEmpty(name)) name = id;
            if (items.Exists(x => x.Name == name)) continue;
            var item = new Item { Name = name, Id = id, Pct = b[0], Mac = MacFromId(id) };
            int k = KindFromCategory(Prop(inst, Category));
            item.Kind = k >= 0 ? k : Kind(name);
            item.Link = id.StartsWith("BTHLE", StringComparison.OrdinalIgnoreCase) ? "Bluetooth LE" : "Bluetooth";
            var cn = Prop(inst, IsConnected); if (cn != null && cn.Length > 0) item.Connected = cn[0] != 0;
            if (!item.Connected) { var pc = ParentConnected(id); if (pc.HasValue) item.Connected = pc.Value; }
            var ch = Prop(inst, Charging); if (ch != null && ch.Length > 0) item.Charging = ch[0] != 0;
            items.Add(item);
        }
        // mandos (un Xbox por Bluetooth ya puede venir de la lectura anterior: no duplicarlo)
        bool btXbox = items.Exists(x => x.Name.ToLowerInvariant().Contains("xbox"));
        foreach (var p in Pads.Read())
        {
            if (p.Pad >= 0 && btXbox) continue;
            string n = p.Name; int k = 2;
            while (items.Exists(x => x.Name == p.Name)) p.Name = n + " " + k++;
            items.Add(p);
        }
        lastRefresh = DateTime.Now;

        menu.Items.Clear();
        foreach (var it in items) menu.Items.Add(it.Name + ": " + it.Pct + "%").Enabled = false;
        if (items.Count > 0) menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(T("Actualizar ahora", "Refresh now"), null, (s, e) => Refresh());
        menu.Items.Add(T("Salir", "Exit"), null, (s, e) => Exit());

        Render(items.FindAll(x => x.Connected)); // el widget solo muestra los dispositivos online
        Place();
        Trim();
    }

    static void Trim()
    {
        GC.Collect();
        Native.SetProcessWorkingSetSize(Native.GetCurrentProcess(), (IntPtr)(-1), (IntPtr)(-1));
    }

    // ---------- dibujo ----------
    static GraphicsPath Round(float x, float y, float w, float h, float r)
    {
        var p = new GraphicsPath();
        float d = r * 2;
        p.AddArc(x, y, d, d, 180, 90); p.AddArc(x + w - d, y, d, d, 270, 90);
        p.AddArc(x + w - d, y + h - d, d, d, 0, 90); p.AddArc(x, y + h - d, d, d, 90, 90);
        p.CloseFigure();
        return p;
    }

    // glifo dibujado en una caja de 24x24 unidades
    static void Glyph(Graphics g, int kind, Color col, float ox, float oy, float s, float pw = 2f)
    {
        var st = g.Save();
        g.TranslateTransform(ox, oy);
        g.ScaleTransform(s / 24f, s / 24f);
        using (var pen = new Pen(col, pw) { LineJoin = LineJoin.Round, StartCap = LineCap.Round, EndCap = LineCap.Round })
        using (var br = new SolidBrush(col))
        {
            if (kind == 1)
            {   // raton: cuerpo en pastilla, botones y rueda
                using (var p = Round(5.2f, 1.8f, 13.6f, 20.4f, 6.8f)) g.DrawPath(pen, p);
                g.DrawLine(pen, 5.2f, 10.6f, 18.8f, 10.6f);
                g.DrawLine(pen, 12f, 1.8f, 12f, 4.2f);
                using (var p = Round(10.9f, 4.9f, 2.2f, 3.8f, 1.1f)) g.FillPath(br, p);
            }
            else if (kind == 3)
            {   // auriculares: diadema y dos almohadillas
                g.DrawArc(pen, 4.8f, 3.4f, 14.4f, 14.4f, 180, 180);
                g.DrawLine(pen, 4.8f, 10.6f, 4.8f, 13.6f); g.DrawLine(pen, 19.2f, 10.6f, 19.2f, 13.6f);
                using (var p = Round(3.4f, 12.6f, 4.2f, 7f, 1.9f)) g.FillPath(br, p);
                using (var p = Round(16.4f, 12.6f, 4.2f, 7f, 1.9f)) g.FillPath(br, p);
            }
            else if (kind == 2)
            {   // teclado: marco, dos filas de teclas y barra espaciadora
                using (var p = Round(1.4f, 5.2f, 21.2f, 13.6f, 3.2f)) g.DrawPath(pen, p);
                for (int i = 0; i < 5; i++) using (var k = Round(4.2f + i * 3.5f, 8.3f, 2.2f, 2.2f, 0.6f)) g.FillPath(br, k);
                for (int i = 0; i < 4; i++) using (var k = Round(5.9f + i * 3.5f, 11.7f, 2.2f, 2.2f, 0.6f)) g.FillPath(br, k);
                using (var k = Round(7.4f, 15f, 9.2f, 1.9f, 0.95f)) g.FillPath(br, k);
            }
            else
            {   // bateria generica
                using (var p = Round(1.8f, 6.4f, 17.6f, 11.2f, 2.6f)) g.DrawPath(pen, p);
                using (var k = Round(20.4f, 10f, 2f, 4f, 1f)) g.FillPath(br, k);
                using (var k = Round(4.6f, 9.2f, 8f, 5.6f, 1.2f)) g.FillPath(br, k);
            }
        }
        g.Restore(st);
    }

    // ---- iconos y texto como contornos vectoriales: nitidos a cualquier resolucion, sin efectos ----
    static FontFamily Fam(params string[] names)
    {
        foreach (var n in names) { try { return new FontFamily(n); } catch { } }
        return FontFamily.GenericSansSerif;
    }

    // centra el contorno en (cx,cy); si maxSide > 0 lo escala para que su lado mayor mida maxSide
    static void CenterPath(GraphicsPath p, float cx, float cy, float maxSide)
    {
        var b = p.GetBounds();
        using (var m = new Matrix())
        {
            m.Translate(-(b.X + b.Width / 2f), -(b.Y + b.Height / 2f));
            if (maxSide > 0) { float sc = maxSide / Math.Max(b.Width, b.Height); m.Scale(sc, sc, MatrixOrder.Append); }
            m.Translate(cx, cy, MatrixOrder.Append);
            p.Transform(m);
        }
    }

    static void MovePath(GraphicsPath p, float dx, float dy)
    {
        using (var m = new Matrix()) { m.Translate(dx, dy); p.Transform(m); }
    }

    // iconos de la fuente del sistema Segoe Fluent Icons (Windows 11) o Segoe MDL2 Assets (Windows 10)
    static GraphicsPath IconPath(int kind, float cx, float cy, float size)
    {
        string ch = kind == 1 ? "" : kind == 2 ? "" : kind == 3 ? "" : kind == 4 ? "" : ""; // raton, teclado, auriculares, mando, bluetooth
        var p = new GraphicsPath();
        using (var ff = Fam("Segoe Fluent Icons", "Segoe MDL2 Assets")) p.AddString(ch, ff, 0, 100f, PointF.Empty, StringFormat.GenericTypographic);
        CenterPath(p, cx, cy, size);
        return p;
    }

    static GraphicsPath TextPath(string s, float em)
    {
        var p = new GraphicsPath();
        using (var ff = Fam("Bahnschrift SemiBold", "Segoe UI Semibold", "Segoe UI")) p.AddString(s, ff, 0, em, PointF.Empty, StringFormat.GenericTypographic);
        return p;
    }

    // dibuja el widget en todas las barras de tareas (una por monitor)
    void Render(List<Item> items)
    {
        current = items;
        var live = LiveTrays();
        foreach (var b in bars.ToArray()) if (!live.Contains(b.Tray) || !Native.IsWindow(b.Tray)) RemoveBar(b);
        foreach (var t in live) RenderBar(Attach(t), items);
    }

    void RenderBar(Bar bar, List<Item> items)
    {
        if (bar.Bmp != IntPtr.Zero) { Native.DeleteObject(bar.Bmp); bar.Bmp = IntPtr.Zero; }
        bar.Width = 0;
        bar.Placed = false;
        bar.Items = items;
        if (items.Count == 0) { bar.Form.Hide(); return; }

        Native.RECT tb;
        Native.GetWindowRect(bar.Tray, out tb);
        int h = Math.Max(24, tb.bottom - tb.top);
        float glyph = h * 0.5f, fs = h * 0.3f, gap = h * 0.2f, pad = h * 0.12f;
        bool light = LightTheme();

        // pasada 1: contornos de texto e icono, centrados en (0,0), para medir su ancho real
        var tps = new List<GraphicsPath>(); var ips = new List<GraphicsPath>();
        var tws = new List<float>(); var iws = new List<float>();
        float gapTI = gap * 0.75f, gapItems = gap * 1.7f, total = pad;
        foreach (var it in items)
        {
            var tp = TextPath(it.Pct + "%", fs * 1.08f); CenterPath(tp, 0, 0, 0);
            var ip = IconPath(it.Kind, 0, 0, glyph);
            tps.Add(tp); ips.Add(ip);
            tws.Add(tp.GetBounds().Width); iws.Add(ip.GetBounds().Width);
            total += tws[tws.Count - 1] + gapTI + iws[iws.Count - 1] + gapItems;
        }
        int width = (int)Math.Ceiling(total);
        bar.Height = h;
        bar.Trail = gapItems;
        bar.X0 = new float[items.Count]; bar.X1 = new float[items.Count];

        using (var bmp = new Bitmap(width, h, System.Drawing.Imaging.PixelFormat.Format32bppArgb))
        using (var g = Graphics.FromImage(bmp))
        {
            g.Clear(Color.FromArgb(1, 0, 0, 0)); // casi transparente: capta el clic derecho
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            float x = pad, cy = h / 2f;
            for (int i = 0; i < items.Count; i++)
            {
                var it = items[i];
                float itemW = tws[i] + gapTI + iws[i];
                bar.X0[i] = x - gapItems * 0.3f;
                bar.X1[i] = x + itemW + gapItems * 0.5f;
                // mismos colores de nivel que el panel (versiones mas oscuras en tema claro)
                Color pc;
                if (!it.Connected) pc = light ? Color.FromArgb(110, 120, 135) : Dim;
                else if (it.Charging) pc = light ? Color.FromArgb(10, 150, 80) : Grn;
                else if (it.Pct <= 20) pc = light ? Color.FromArgb(205, 30, 60) : Red;
                else if (it.Pct <= 50) pc = light ? Color.FromArgb(185, 135, 0) : Yel;
                else pc = light ? Color.FromArgb(0, 135, 160) : Cyan;
                // texto e icono centrados en el mismo eje vertical (centro de su trazo real)
                MovePath(tps[i], x + tws[i] / 2f, cy);
                MovePath(ips[i], x + tws[i] + gapTI + iws[i] / 2f, cy);
                // porcentaje con color de nivel, icono blanco (oscuro en tema claro)
                using (var b = new SolidBrush(pc)) g.FillPath(b, tps[i]);
                using (var b = new SolidBrush(light ? Color.FromArgb(32, 32, 32) : Color.White)) g.FillPath(b, ips[i]);
                tps[i].Dispose(); ips[i].Dispose();
                x += itemW + gapItems;
            }
            bar.Bmp = bmp.GetHbitmap(Color.FromArgb(0));
            bar.Width = width;
        }

        Commit(bar);
    }

    // ---------- panel cyberpunk ----------
    static readonly Color Cyan = Color.FromArgb(0, 238, 255), Mag = Color.FromArgb(255, 32, 160), Yel = Color.FromArgb(255, 225, 0),
        Grn = Color.FromArgb(60, 255, 140), Red = Color.FromArgb(255, 64, 96), Dim = Color.FromArgb(120, 150, 175), Txt = Color.FromArgb(215, 238, 248);

    static Color A(Color c, int a) { return Color.FromArgb(a, c); }

    Bitmap DrawPanel(Item it, float s)
    {
        const int W = 300, H = 212, M = 12;
        var bmp = new Bitmap((int)Math.Ceiling((W + 2 * M) * s), (int)Math.Ceiling((H + 2 * M) * s), System.Drawing.Imaging.PixelFormat.Format32bppArgb);
        using (var g = Graphics.FromImage(bmp))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.AntiAlias;
            g.ScaleTransform(s, s);
            g.TranslateTransform(M, M);

            Color pc = it.Charging ? Grn : it.Pct <= 20 ? Red : it.Pct <= 50 ? Yel : Cyan;
            if (!it.Connected) pc = Dim;

            var pts = new[] { new PointF(0, 0), new PointF(W - 16, 0), new PointF(W, 16), new PointF(W, H), new PointF(16, H), new PointF(0, H - 16) };
            using (var path = new GraphicsPath())
            {
                path.AddPolygon(pts);
                // resplandor exterior
                for (int k = 6; k >= 1; k--) using (var gp = new Pen(A(Cyan, 12), k * 2.2f) { LineJoin = LineJoin.Round }) g.DrawPath(gp, path);
                using (var bg = new SolidBrush(Color.FromArgb(238, 8, 10, 20))) g.FillPath(bg, path);
                g.SetClip(path);
                using (var gr = new LinearGradientBrush(new RectangleF(0, 0, W, 90), A(Cyan, 46), A(Cyan, 0), 90f)) g.FillRectangle(gr, 0, 0, W, 90);
                using (var gr = new LinearGradientBrush(new RectangleF(0, H - 50, W, 50), A(Mag, 0), A(Mag, 26), 90f)) g.FillRectangle(gr, 0, H - 50, W, 50);
                using (var sl = new Pen(Color.FromArgb(34, 0, 0, 0), 1f)) for (int y = 1; y < H; y += 3) g.DrawLine(sl, 0, y, W, y);
                g.ResetClip();
                using (var bd = new Pen(A(Cyan, 235), 1.4f) { LineJoin = LineJoin.Miter }) g.DrawPath(bd, path);
            }
            // acentos magenta / cian
            using (var b = new SolidBrush(Mag)) { g.FillRectangle(b, 0, 0, 54, 3); g.FillRectangle(b, W - 3, H - 22, 3, 22); }
            using (var b = new SolidBrush(Cyan)) { g.FillRectangle(b, 60, 0, 8, 3); g.FillRectangle(b, 16, H - 3, 30, 3); }

            using (var fSm = new Font("Consolas", 9f, FontStyle.Bold, GraphicsUnit.Pixel))
            using (var fTi = new Font("Consolas", 8f, FontStyle.Regular, GraphicsUnit.Pixel))
            using (var fRow = new Font("Consolas", 10f, FontStyle.Regular, GraphicsUnit.Pixel))
            using (var fRowB = new Font("Consolas", 10f, FontStyle.Bold, GraphicsUnit.Pixel))
            using (var fName = new Font("Bahnschrift SemiBold", 20f, FontStyle.Regular, GraphicsUnit.Pixel))
            using (var fBig = new Font("Bahnschrift SemiBold", 46f, FontStyle.Regular, GraphicsUnit.Pixel))
            using (var fPct = new Font("Bahnschrift SemiBold", 17f, FontStyle.Regular, GraphicsUnit.Pixel))
            using (var sf = new StringFormat(StringFormat.GenericTypographic) { Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap })
            {
                // cabecera
                using (var b = new SolidBrush(A(Cyan, 190))) g.DrawString(T("// ENLACE ACTIVO", "// ACTIVE LINK"), fSm, b, 16, 13, StringFormat.GenericTypographic);
                string st = it.Connected ? "ONLINE" : "OFFLINE";
                Color sc = it.Connected ? Grn : Red;
                float sw = g.MeasureString(st, fSm, 200, StringFormat.GenericTypographic).Width;
                using (var b = new SolidBrush(sc)) { g.DrawString(st, fSm, b, W - 26 - sw, 13, StringFormat.GenericTypographic); g.FillEllipse(b, W - 26 - sw - 11, 14.5f, 6, 6); }
                using (var b = new SolidBrush(A(sc, 60))) g.FillEllipse(b, W - 26 - sw - 14, 11.5f, 12, 12);

                // nombre con efecto glitch
                var nr = new RectangleF(16, 30, W - 32, 28);
                using (var b = new SolidBrush(A(Mag, 170))) g.DrawString(it.Name, fName, b, new RectangleF(nr.X - 1.6f, nr.Y, nr.Width, nr.Height), sf);
                using (var b = new SolidBrush(A(Cyan, 130))) g.DrawString(it.Name, fName, b, new RectangleF(nr.X + 1.6f, nr.Y, nr.Width, nr.Height), sf);
                using (var b = new SolidBrush(Color.FromArgb(245, 250, 255))) g.DrawString(it.Name, fName, b, nr, sf);

                // etiqueta de tipo + icono
                string[] tipos = ES ? new[] { "DISPOSITIVO", "RATÓN", "TECLADO", "AUDIO", "MANDO" } : new[] { "DEVICE", "MOUSE", "KEYBOARD", "AUDIO", "GAMEPAD" };
                string tipo = tipos[Math.Max(0, Math.Min(4, it.Kind))];
                float tw = g.MeasureString(tipo, fSm, 200, StringFormat.GenericTypographic).Width;
                using (var p = new Pen(A(Mag, 220), 1f)) g.DrawRectangle(p, 16, 60, tw + 12, 15);
                using (var b = new SolidBrush(Mag)) g.DrawString(tipo, fSm, b, 22, 63, StringFormat.GenericTypographic);
                using (var ip = IconPath(it.Kind, W - 50 + 15, 48 + 15, 30))
                using (var b = new SolidBrush(Color.White)) g.FillPath(b, ip);

                // porcentaje grande
                string num = it.Pct.ToString();
                for (int dx = -1; dx <= 1; dx++) for (int dy = -1; dy <= 1; dy++)
                    if (dx != 0 || dy != 0) using (var b = new SolidBrush(A(pc, 28))) g.DrawString(num, fBig, b, 14 + dx * 1.5f, 80 + dy * 1.5f, StringFormat.GenericTypographic);
                using (var b = new SolidBrush(pc)) g.DrawString(num, fBig, b, 14, 80, StringFormat.GenericTypographic);
                float nw = g.MeasureString(num, fBig, 400, StringFormat.GenericTypographic).Width;
                using (var b = new SolidBrush(A(pc, 170))) g.DrawString("%", fPct, b, 14 + nw + 1, 98, StringFormat.GenericTypographic);

                // barra segmentada
                const float bx = 128, by = 92, bw = W - 16 - 128, bh = 26;
                int segs = 20; float gap = 2.2f, sgw = (bw - gap * (segs - 1)) / segs;
                int filled = it.Pct <= 0 ? 0 : Math.Max(1, (int)Math.Ceiling(it.Pct / 5.0));
                for (int i = 0; i < segs; i++)
                {
                    float x = bx + i * (sgw + gap);
                    if (i < filled)
                    {
                        using (var b = new SolidBrush(A(pc, 40))) g.FillRectangle(b, x - 1.2f, by - 1.5f, sgw + 2.4f, bh + 3);
                        using (var b = new SolidBrush(pc)) g.FillRectangle(b, x, by, sgw, bh);
                    }
                    else using (var b = new SolidBrush(Color.FromArgb(30, 255, 255, 255))) g.FillRectangle(b, x, by, sgw, bh);
                }
                using (var b = new SolidBrush(A(Dim, 230))) g.DrawString(T("NIVEL DE ENERGÍA", "POWER LEVEL"), fTi, b, bx, 123, StringFormat.GenericTypographic);
                if (it.Charging)
                {
                    float lx = W - 16 - 66;
                    using (var b = new SolidBrush(Grn))
                    {
                        g.FillPolygon(b, new[] { new PointF(lx + 5, 122), new PointF(lx, 129), new PointF(lx + 3.6f, 129), new PointF(lx + 2.4f, 135), new PointF(lx + 8, 127.5f), new PointF(lx + 4.4f, 127.5f) });
                        g.DrawString(T("CARGANDO", "CHARGING"), fTi, b, lx + 11, 123, StringFormat.GenericTypographic);
                    }
                }

                // separador
                using (var p = new Pen(A(Cyan, 70), 1f)) g.DrawLine(p, 16, 150, W - 16, 150);
                using (var b = new SolidBrush(A(Cyan, 220))) g.FillRectangle(b, 16, 149, 34, 2);

                // datos
                string[] lab = ES ? new[] { "ENLACE", "DIRECCIÓN", "FUENTE" } : new[] { "LINK", "ADDRESS", "SOURCE" };
                string[] val = { it.Link, it.Mac, it.Charging ? T("CARGADOR", "CHARGER") : T("BATERÍA", "BATTERY") };
                for (int i = 0; i < lab.Length; i++)
                {
                    float y = 160 + i * 15.5f;
                    using (var b = new SolidBrush(A(Dim, 235))) g.DrawString(lab[i], fRow, b, 16, y, StringFormat.GenericTypographic);
                    using (var b = new SolidBrush(i == 2 && it.Charging ? Grn : Txt)) g.DrawString(val[i], fRowB, b, 112, y, StringFormat.GenericTypographic);
                }
                // decoracion inferior
                using (var p = new Pen(A(Mag, 200), 1.6f)) for (int i = 0; i < 3; i++) g.DrawLine(p, W - 40 + i * 6, H - 10, W - 34 + i * 6, H - 18);
            }
        }
        return bmp;
    }

    bool dirty, trimPending;

    // lectura ligera de un solo dispositivo (sin redibujar el widget)
    void UpdateItem(Item it)
    {
        if (it.Hid != null || it.Pad >= 0)
        {
            int old = it.Pct;
            bool ok = Pads.Update(it);
            if (ok != it.Connected || it.Pct != old) dirty = true;
            it.Connected = ok;
            return;
        }
        uint inst;
        if (Native.CM_Locate_DevNodeW(out inst, it.Id, 0) != 0) return;
        var b = Prop(inst, Battery);
        if (b != null && b.Length > 0 && b[0] <= 100) { if (b[0] != it.Pct) dirty = true; it.Pct = b[0]; }
        var cn = Prop(inst, IsConnected);
        if (cn != null && cn.Length > 0)
        {
            bool c = cn[0] != 0;
            if (!c) { var pc = ParentConnected(it.Id); if (pc.HasValue) c = pc.Value; }
            if (c != it.Connected) dirty = true; it.Connected = c;
        }
        var ch = Prop(inst, Charging); if (ch != null && ch.Length > 0) it.Charging = ch[0] != 0;
    }

    // seguridad: si el cursor ya no esta sobre el widget, ocultar el panel
    void CheckHover()
    {
        if (panel == null || panel.IsDisposed || !panel.Visible || hoverBar == null || hoverBar.Form == null || hoverBar.Form.IsDisposed) return;
        Native.RECT wr; Native.GetWindowRect(hoverBar.Form.Handle, out wr);
        var p = Control.MousePosition;
        if (p.X < wr.left || p.X >= wr.right || p.Y < wr.top || p.Y >= wr.bottom) HidePanel();
    }

    void ShowPanel(Bar bar, int idx)
    {
        Item it = bar.Items[idx];
        if ((DateTime.Now - lastRefresh).TotalSeconds > 60) { UpdateItem(it); lastRefresh = DateTime.Now; }
        tipText = it.Name;
        hoverBar = bar;
        float s = Math.Max(0.8f, bar.Height / 48f);
        Bitmap bmp = DrawPanel(it, s);
        if (panelBmp != IntPtr.Zero) Native.DeleteObject(panelBmp);
        panelW = bmp.Width; panelH = bmp.Height;
        panelBmp = bmp.GetHbitmap(Color.FromArgb(0));
        bmp.Dispose();

        Native.RECT wr; Native.GetWindowRect(bar.Form.Handle, out wr);
        int cx = wr.left + (int)((bar.X0[idx] + bar.X1[idx]) / 2);
        var scr = Screen.FromPoint(new Point(cx, wr.top)).Bounds;   // el monitor donde esta ESTA barra
        panelX = Math.Max(scr.Left + 4, Math.Min(scr.Right - panelW - 4, cx - panelW / 2));
        panelY = wr.top - panelH + (int)(6 * s);

        if (panel == null || panel.IsDisposed) panel = new Panel();
        fadeAlpha = 0;
        PanelDraw();
        if (!panel.Visible) panel.Show();
        Native.SetWindowPos(panel.Handle, (IntPtr)(-1), 0, 0, 0, 0, 0x13);
        fade.Interval = 16;
        fade.Tick -= FadeStep; fade.Tick += FadeStep;
        fade.Start();
    }

    void FadeStep(object sender, EventArgs e)
    {
        fadeAlpha += 51;
        if (fadeAlpha >= 255) { fadeAlpha = 255; fade.Stop(); }
        PanelDraw();
    }

    void PanelDraw()
    {
        if (panel == null || panelBmp == IntPtr.Zero) return;
        IntPtr screen = Native.GetDC(IntPtr.Zero), mem = Native.CreateCompatibleDC(screen);
        IntPtr old = Native.SelectObject(mem, panelBmp);
        var pt = new Native.POINT { x = panelX, y = panelY - (int)((255 - fadeAlpha) / 255f * 8) }; // sube suavemente
        var sz = new Native.SIZE { cx = panelW, cy = panelH };
        var src = new Native.POINT();
        var bl = new Native.BLEND { op = 0, flags = 0, alpha = (byte)fadeAlpha, format = 1 };
        Native.UpdateLayeredWindow(panel.Handle, screen, ref pt, ref sz, mem, ref src, 0, ref bl, 2);
        Native.SelectObject(mem, old);
        Native.DeleteDC(mem);
        Native.ReleaseDC(IntPtr.Zero, screen);
    }

    void HidePanel()
    {
        tipText = null;
        hoverBar = null;
        fade.Stop();
        if (panel != null && !panel.IsDisposed && panel.Visible) panel.Hide();
        if (panelBmp != IntPtr.Zero) { Native.DeleteObject(panelBmp); panelBmp = IntPtr.Zero; trimPending = true; }
    }

    // ---------- posicion ----------
    // Al arrancar el PC, TrayNotifyWnd puede declarar un tamano provisional durante un buen rato (Windows 11 lo
    // actualiza tarde), asi que el widget quedaba lejos de los iconos. La fuente fiable es la posicion real de los
    // iconos de la bandeja (UI Automation, en un hilo aparte para no bloquear la interfaz). Mientras no se conozca
    // ese dato el widget permanece oculto en vez de colocarse a ojo.
    // (el estado de la medicion vive en cada Bar: UiaLeft, UiaFor, Probing, AttachTime)
    static readonly TimeSpan Settle = TimeSpan.FromMinutes(10);   // fase de arranque: se mide cada segundo
    static readonly TimeSpan Grace = TimeSpan.FromSeconds(45);    // si UIA no responde, se usa TrayNotifyWnd pasado este tiempo

    void StartProbe(Bar bar, int minX, int hw)
    {
        IntPtr tray = bar.Tray;
        bar.Probing = true;
        ThreadPool.QueueUserWorkItem(delegate
        {
            // proceso auxiliar efimero: asi UI Automation (decenas de MB) nunca se carga en el proceso del widget
            int l = int.MinValue;
            try
            {
                var psi = new ProcessStartInfo(Application.ExecutablePath, "--probe " + (long)tray + " " + minX);
                psi.UseShellExecute = false; psi.CreateNoWindow = true; psi.RedirectStandardOutput = true;
                using (var pr = Process.Start(psi))
                {
                    string o = pr.StandardOutput.ReadToEnd();
                    if (!pr.WaitForExit(8000)) { try { pr.Kill(); } catch { } }
                    else if (!int.TryParse(o.Trim(), out l)) l = int.MinValue;
                }
            }
            catch { }
            if (!bar.Dead)
            {
                if (l != int.MinValue) bar.UiaLeft = l;
                bar.UiaFor = hw;
            }
            bar.Probing = false;
        });
    }

    // Monitores secundarios: no tienen iconos de bandeja, solo el reloj (y el boton de mostrar escritorio) en el
    // extremo derecho. Se usa el borde del reloj si Windows lo expone como ventana (Windows 10) y, si no (Windows 11
    // lo dibuja con XAML), se estima su ancho a partir de la altura de la barra.
    static bool SecondaryLeft(IntPtr tray, out int left)
    {
        Native.RECT tb, r; Native.GetWindowRect(tray, out tb);
        foreach (var cls in new[] { "TrayNotifyWnd", "ClockButton" })
        {
            IntPtr c = Native.FindWindowEx(tray, IntPtr.Zero, cls, null);
            if (c != IntPtr.Zero && Native.GetWindowRect(c, out r) && r.right - r.left >= 24 && r.left > tb.left && r.right <= tb.right + 2)
            { left = r.left; return true; }
        }
        left = tb.right - (int)((tb.bottom - tb.top) * 2.2f);
        return true;
    }

    // borde izquierdo de la zona de notificaciones (px de pantalla); false si aun no es fiable
    bool TrayLeft(Bar bar, out int left)
    {
        left = 0;
        IntPtr tray = bar.Tray;
        if (!bar.Primary) return SecondaryLeft(tray, out left);
        Native.RECT tb; Native.GetWindowRect(tray, out tb);
        int hw = int.MinValue;
        IntPtr notify = Native.FindWindowEx(tray, IntPtr.Zero, "TrayNotifyWnd", null);
        Native.RECT nr;
        if (notify != IntPtr.Zero && Native.GetWindowRect(notify, out nr) && nr.right - nr.left >= 24 && nr.left > tb.left && nr.right <= tb.right + 2) hw = nr.left;

        // Windows 10 y anteriores: TrayNotifyWnd es fiable en cuanto tiene tamano
        if (Native.FindWindowEx(tray, IntPtr.Zero, "Windows.UI.Composition.DesktopWindowContentBridge", null) == IntPtr.Zero)
        {
            if (hw == int.MinValue) return false;
            left = hw; return true;
        }

        // Windows 11: medir con UIA durante el arranque, cuando cambia TrayNotifyWnd y cada minuto por seguridad
        TimeSpan age = DateTime.UtcNow - bar.AttachTime;
        if (!bar.Probing && (age < Settle || hw != bar.UiaFor || ticks % 60 == 0)) StartProbe(bar, tb.left + (tb.right - tb.left) / 2, hw);
        if (bar.UiaLeft != int.MinValue) { left = bar.UiaLeft; return true; }
        if (age > Grace && hw != int.MinValue) { left = hw; return true; }
        return false;
    }

    // posicion relativa a la barra de tareas (el widget es su ventana hija)
    bool Position(Bar bar, out Native.POINT pt)
    {
        pt = new Native.POINT();
        int left;
        if (!TrayLeft(bar, out left)) return false;
        Native.RECT tb; Native.GetWindowRect(bar.Tray, out tb);
        pt.x = left - tb.left - bar.Width + (int)bar.Trail - 8;
        pt.y = 0;
        return true;
    }

    // dibuja el widget en su posicion; si la bandeja aun no esta lista lo deja oculto y Place() lo reintenta
    void Commit(Bar bar)
    {
        Native.POINT pt;
        if (bar.Bmp == IntPtr.Zero || !Position(bar, out pt))
        {
            if (bar.Form.Visible) bar.Form.Hide();
            bar.Placed = false;
            return;
        }
        if (Native.GetParent(bar.Form.Handle) != bar.Tray) { bar.Form.Hide(); bar.Placed = false; return; }   // jamas mostrar fuera de la barra
        IntPtr screen = Native.GetDC(IntPtr.Zero), mem = Native.CreateCompatibleDC(screen);
        IntPtr old = Native.SelectObject(mem, bar.Bmp);
        var sz = new Native.SIZE { cx = bar.Width, cy = bar.Height };
        var src = new Native.POINT();
        var bl = new Native.BLEND { op = 0, flags = 0, alpha = 255, format = 1 };
        if (!bar.Form.Visible) bar.Form.Show();
        Native.UpdateLayeredWindow(bar.Form.Handle, screen, ref pt, ref sz, mem, ref src, 0, ref bl, 2);
        bar.LastX = pt.x;
        bar.Placed = true;
        Native.SelectObject(mem, old);
        Native.DeleteDC(mem);
        Native.ReleaseDC(IntPtr.Zero, screen);
    }

    void Place()
    {
        if (current.Count == 0) return;
        // monitores conectados/desconectados, barra secundaria activada/desactivada o explorador reiniciado
        var live = LiveTrays();
        bool changed = live.Count != bars.Count;
        foreach (var t in live) if (!bars.Exists(b => b.Tray == t)) changed = true;
        if (changed) { Render(current); return; }
        foreach (var bar in bars.ToArray()) { if (!bar.Dead) PlaceBar(bar); }
    }

    void PlaceBar(Bar bar)
    {
        Native.RECT tb; Native.GetWindowRect(bar.Tray, out tb);
        // si el widget dejo de ser hijo de la barra (handle recreado) NUNCA dibujarlo: se descarta y se recrea acoplado
        if (bar.Form == null || bar.Form.IsDisposed || (bar.Form.IsHandleCreated && Native.GetParent(bar.Form.Handle) != bar.Tray))
        {
            RemoveBar(bar); Render(current); return;
        }
        // la barra cambio de tamano (p. ej. otro DPI): redibujar solo esa
        if (bar.Width == 0 || tb.bottom - tb.top != bar.Height) { RenderBar(bar, current); return; }
        if (!bar.Placed) { Commit(bar); return; }
        Native.POINT pt;
        if (!Position(bar, out pt)) { Commit(bar); return; }
        // solo tocar la ventana si algo cambio (mover) o si algo se puso por encima (z-order)
        if (pt.x != bar.LastX) { Native.MoveLayered(bar.Form.Handle, IntPtr.Zero, ref pt, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, 0, IntPtr.Zero, 0); bar.LastX = pt.x; }
        if (Native.GetWindow(bar.Form.Handle, 3) != IntPtr.Zero) // GW_HWNDPREV: hay algo encima
            Native.SetWindowPos(bar.Form.Handle, IntPtr.Zero, 0, 0, 0, 0, 0x13); // HWND_TOP entre los hijos de la barra
    }
}
