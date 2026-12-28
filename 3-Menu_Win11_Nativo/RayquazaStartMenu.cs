using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace RayquazaStartMenu
{
    public class AppItem
    {
        public string Name { get; set; }
        public string Subtitle { get; set; }
        public string Target { get; set; }
        public string Arguments { get; set; }
        public string Keywords { get; set; }
        public ImageSource Icon { get; set; }
        public bool IsPinned { get; set; }
        public bool IsSystem { get; set; }
    }

    public static class NativeMethods
    {
        public const int WH_KEYBOARD_LL = 13;
        public const int WM_KEYDOWN = 0x0100;
        public const int WM_KEYUP = 0x0101;
        public const int WM_SYSKEYDOWN = 0x0104;
        public const int WM_SYSKEYUP = 0x0105;
        public const int VK_LWIN = 0x5B;
        public const int VK_RWIN = 0x5C;
        public const byte VK_LCONTROL = 0xA2;
        public const uint KEYEVENTF_KEYUP = 0x0002;
        public const uint LLKHF_INJECTED = 0x00000010;

        public delegate IntPtr LowLevelKeyboardProc(int nCode, IntPtr wParam, IntPtr lParam);

        [StructLayout(LayoutKind.Sequential)]
        public struct KBDLLHOOKSTRUCT
        {
            public uint vkCode;
            public uint scanCode;
            public uint flags;
            public uint time;
            public IntPtr dwExtraInfo;
        }

        [DllImport("user32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        public static extern IntPtr SetWindowsHookEx(int idHook, LowLevelKeyboardProc lpfn, IntPtr hMod, uint dwThreadId);

        [DllImport("user32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool UnhookWindowsHookEx(IntPtr hhk);

        [DllImport("user32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        public static extern IntPtr CallNextHookEx(IntPtr hhk, int nCode, IntPtr wParam, IntPtr lParam);

        [DllImport("kernel32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        public static extern IntPtr GetModuleHandle(string lpModuleName);

        [DllImport("user32.dll")]
        public static extern void keybd_event(byte bVk, byte bScan, uint dwFlags, UIntPtr dwExtraInfo);

        [DllImport("user32.dll")]
        public static extern bool SetForegroundWindow(IntPtr hWnd);

        [DllImport("user32.dll", CharSet = CharSet.Auto)]
        public static extern IntPtr FindWindow(string lpClassName, string lpWindowName);

        [DllImport("user32.dll", CharSet = CharSet.Auto)]
        public static extern IntPtr FindWindowEx(IntPtr hwndParent, IntPtr hwndChildAfter, string lpszClass, string lpszWindow);

        [DllImport("user32.dll")]
        public static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);

        [DllImport("user32.dll", SetLastError = true)]
        public static extern int GetWindowLong(IntPtr hWnd, int nIndex);

        [DllImport("user32.dll", SetLastError = true)]
        public static extern int SetWindowLong(IntPtr hWnd, int nIndex, int dwNewLong);

        [DllImport("user32.dll")]
        public static extern bool SetLayeredWindowAttributes(IntPtr hwnd, uint crKey, byte bAlpha, uint dwFlags);

        public static void HideWin10VolumeOSD()
        {
            try
            {
                IntPtr hwnd = FindWindow("NativeHWNDHost", "");
                if (hwnd != IntPtr.Zero && FindWindowEx(hwnd, IntPtr.Zero, "DirectUIHWND", null) != IntPtr.Zero)
                {
                    int ex = GetWindowLong(hwnd, -20); // GWL_EXSTYLE
                    if ((ex & 0x80000) == 0) // WS_EX_LAYERED
                    {
                        SetWindowLong(hwnd, -20, ex | 0x80000 | 0x20); // WS_EX_LAYERED | WS_EX_TRANSPARENT
                        SetLayeredWindowAttributes(hwnd, 0, 0, 0x2); // LWA_ALPHA = 0 (100% invisible forever, zero flash!)
                    }
                    ShowWindow(hwnd, 0); // SW_HIDE
                }
            }
            catch { }
        }

        // Acrylic / Blur Behind for Windows 10
        [StructLayout(LayoutKind.Sequential)]
        public struct AccentPolicy
        {
            public int AccentState;
            public int AccentFlags;
            public int GradientColor;
            public int AnimationId;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct WindowCompositionAttributeData
        {
            public int Attribute;
            public IntPtr Data;
            public int SizeOfData;
        }

        [DllImport("user32.dll")]
        public static extern int SetWindowCompositionAttribute(IntPtr hwnd, ref WindowCompositionAttributeData data);

        public static void EnableBlur(Window window)
        {
            var helper = new WindowInteropHelper(window);
            var accent = new AccentPolicy();
            accent.AccentState = 3; // ACCENT_ENABLE_BLURBEHIND (works cleanly with rounded corners on Win10)
            accent.AccentFlags = 2;
            int size = Marshal.SizeOf(accent);
            IntPtr ptr = Marshal.AllocHGlobal(size);
            Marshal.StructureToPtr(accent, ptr, false);
            var data = new WindowCompositionAttributeData
            {
                Attribute = 19, // WCA_ACCENT_POLICY
                SizeOfData = size,
                Data = ptr
            };
            SetWindowCompositionAttribute(helper.Handle, ref data);
            Marshal.FreeHGlobal(ptr);
        }

        [DllImport("shell32.dll", CharSet = CharSet.Auto)]
        public static extern IntPtr ExtractIcon(IntPtr hInst, string lpszExeFileName, int nIconIndex);

        [DllImport("user32.dll", SetLastError = true)]
        public static extern bool DestroyIcon(IntPtr hIcon);

        [DllImport("gdi32.dll", SetLastError = true)]
        public static extern bool DeleteObject(IntPtr hObject);

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Auto)]
        private struct SHFILEINFO
        {
            public IntPtr hIcon;
            public int iIcon;
            public uint dwAttributes;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)]
            public string szDisplayName;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 80)]
            public string szTypeName;
        }

        [DllImport("shell32.dll", CharSet = CharSet.Auto)]
        private static extern IntPtr SHGetFileInfo(string pszPath, uint dwFileAttributes, ref SHFILEINFO psfi, uint cbFileInfo, uint uFlags);

        public static ImageSource GetFileIcon(string path)
        {
            try
            {
                if (!string.IsNullOrEmpty(path) && (File.Exists(path) || Directory.Exists(path)))
                {
                    if (path.EndsWith(".url", StringComparison.OrdinalIgnoreCase))
                    {
                        foreach (var line in File.ReadAllLines(path))
                        {
                            if (line.StartsWith("IconFile=", StringComparison.OrdinalIgnoreCase))
                            {
                                string iconFile = line.Substring(9).Trim().Trim('"');
                                if (File.Exists(iconFile))
                                {
                                    using (Icon icoUrl = Icon.ExtractAssociatedIcon(iconFile))
                                    {
                                        if (icoUrl != null) return ToImageSource(icoUrl);
                                    }
                                }
                            }
                        }
                    }

                    SHFILEINFO shinfo = new SHFILEINFO();
                    IntPtr res = SHGetFileInfo(path, 0, ref shinfo, (uint)Marshal.SizeOf(shinfo), 0x100); // SHGFI_ICON (Large)
                    if (res != IntPtr.Zero && shinfo.hIcon != IntPtr.Zero)
                    {
                        try
                        {
                            using (Icon ico = Icon.FromHandle(shinfo.hIcon))
                            {
                                return ToImageSource(ico);
                            }
                        }
                        finally
                        {
                            DestroyIcon(shinfo.hIcon);
                        }
                    }

                    using (Icon icoFallback = Icon.ExtractAssociatedIcon(path))
                    {
                        if (icoFallback != null) return ToImageSource(icoFallback);
                    }
                }
            }
            catch { }
            return null;
        }

        public static ImageSource GetSystemIcon(string dllPath, int index)
        {
            IntPtr hIcon = IntPtr.Zero;
            try
            {
                hIcon = ExtractIcon(IntPtr.Zero, dllPath, index);
                if (hIcon != IntPtr.Zero && hIcon != (IntPtr)1)
                {
                    using (Icon ico = Icon.FromHandle(hIcon))
                    {
                        return ToImageSource(ico);
                    }
                }
            }
            catch { }
            finally
            {
                if (hIcon != IntPtr.Zero && hIcon != (IntPtr)1) DestroyIcon(hIcon);
            }
            return null;
        }

        private static ImageSource ToImageSource(Icon ico)
        {
            using (Bitmap bmp = ico.ToBitmap())
            {
                IntPtr hBitmap = bmp.GetHbitmap();
                try
                {
                    var src = Imaging.CreateBitmapSourceFromHBitmap(
                        hBitmap, IntPtr.Zero, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions());
                    src.Freeze();
                    return src;
                }
                finally
                {
                    DeleteObject(hBitmap);
                }
            }
        }
    }

    public class StartMenuWindow : Window
    {
        private TextBox _searchBox;
        private TextBlock _placeholderText;
        private TextBlock _sectionTitle;
        private Button _toggleAllBtn;
        private WrapPanel _pinnedPanel;
        private StackPanel _listPanel;
        private ScrollViewer _scrollViewer;
        private Border _mainBorder;
        private TranslateTransform _slideTransform;

        private List<AppItem> _allApps = new List<AppItem>();
        private List<AppItem> _pinnedApps = new List<AppItem>();
        private List<AppItem> _currentResults = new List<AppItem>();
        private HashSet<string> _customPinnedNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private string _pinnedFile;
        private bool _showingAllApps = false;
        private bool _isClosingAnim = false;
        private DateTime _lastHideTime = DateTime.MinValue;

        public StartMenuWindow()
        {
            Width = 650;
            Height = 560;
            WindowStyle = WindowStyle.None;
            AllowsTransparency = true;
            Background = System.Windows.Media.Brushes.Transparent;
            Topmost = true;
            ShowInTaskbar = false;
            ResizeMode = ResizeMode.NoResize;

            _pinnedFile = Path.Combine(Path.GetDirectoryName(System.Reflection.Assembly.GetExecutingAssembly().Location), "pinned.txt");
            LoadPinnedNames();
            BuildUI();
            LoadAllApps();
            RenderPinned();

            Deactivated += (s, e) => HideMenu();
            KeyDown += OnWindowKeyDown;
        }

        private void BuildUI()
        {
            _slideTransform = new TranslateTransform(0, 20);

            _mainBorder = new Border
            {
                CornerRadius = new CornerRadius(16),
                Background = new SolidColorBrush(System.Windows.Media.Color.FromArgb(228, 16, 18, 24)),
                BorderBrush = new SolidColorBrush(System.Windows.Media.Color.FromArgb(110, 245, 209, 66)),
                BorderThickness = new Thickness(1),
                Margin = new Thickness(12),
                RenderTransform = _slideTransform,
                Effect = new DropShadowEffect
                {
                    Color = Colors.Black,
                    BlurRadius = 22,
                    ShadowDepth = 4,
                    Opacity = 0.65
                }
            };

            var rootGrid = new Grid();
            rootGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // Search bar
            rootGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // Section header
            rootGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) }); // Grid / List
            rootGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // Footer

            // --- 1. SEARCH BAR ---
            var searchBorder = new Border
            {
                CornerRadius = new CornerRadius(20),
                Background = new SolidColorBrush(System.Windows.Media.Color.FromArgb(200, 26, 29, 38)),
                BorderBrush = new SolidColorBrush(System.Windows.Media.Color.FromArgb(95, 245, 209, 66)),
                BorderThickness = new Thickness(1),
                Margin = new Thickness(24, 22, 24, 14),
                Padding = new Thickness(16, 10, 16, 10)
            };

            var searchGrid = new Grid();
            searchGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            searchGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            var searchIcon = new TextBlock
            {
                Text = "\uE721",
                FontFamily = new System.Windows.Media.FontFamily("Segoe MDL2 Assets"),
                FontSize = 15,
                Foreground = new SolidColorBrush(System.Windows.Media.Color.FromRgb(245, 209, 66)),
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 12, 0)
            };
            Grid.SetColumn(searchIcon, 0);

            _placeholderText = new TextBlock
            {
                Text = "Buscar apps, Windows Update, configuracion o carpetas...",
                Foreground = new SolidColorBrush(System.Windows.Media.Color.FromArgb(145, 200, 208, 224)),
                FontSize = 14,
                FontFamily = new System.Windows.Media.FontFamily("Segoe UI"),
                VerticalAlignment = VerticalAlignment.Center,
                IsHitTestVisible = false
            };
            Grid.SetColumn(_placeholderText, 1);

            _searchBox = new TextBox
            {
                Background = System.Windows.Media.Brushes.Transparent,
                BorderThickness = new Thickness(0),
                Foreground = System.Windows.Media.Brushes.White,
                CaretBrush = new SolidColorBrush(System.Windows.Media.Color.FromRgb(245, 209, 66)),
                FontSize = 14,
                FontFamily = new System.Windows.Media.FontFamily("Segoe UI"),
                VerticalAlignment = VerticalAlignment.Center
            };
            _searchBox.TextChanged += OnSearchTextChanged;
            Grid.SetColumn(_searchBox, 1);

            searchGrid.Children.Add(searchIcon);
            searchGrid.Children.Add(_placeholderText);
            searchGrid.Children.Add(_searchBox);
            searchBorder.Child = searchGrid;
            Grid.SetRow(searchBorder, 0);
            rootGrid.Children.Add(searchBorder);

            // --- 2. SECTION HEADER ---
            var headerGrid = new Grid { Margin = new Thickness(28, 2, 28, 10) };
            headerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            headerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            _sectionTitle = new TextBlock
            {
                Text = "Anclados",
                Foreground = System.Windows.Media.Brushes.White,
                FontSize = 14,
                FontWeight = FontWeights.SemiBold,
                FontFamily = new System.Windows.Media.FontFamily("Segoe UI"),
                VerticalAlignment = VerticalAlignment.Center
            };
            Grid.SetColumn(_sectionTitle, 0);

            _toggleAllBtn = CreatePillButton("Todas las aplicaciones  >");
            _toggleAllBtn.Click += (s, e) =>
            {
                _showingAllApps = !_showingAllApps;
                if (_showingAllApps) RenderAllAppsList();
                else RenderPinned();
            };
            Grid.SetColumn(_toggleAllBtn, 1);

            headerGrid.Children.Add(_sectionTitle);
            headerGrid.Children.Add(_toggleAllBtn);
            Grid.SetRow(headerGrid, 1);
            rootGrid.Children.Add(headerGrid);

            // --- 3. CONTENT AREA ---
            _scrollViewer = new ScrollViewer
            {
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
                Margin = new Thickness(18, 0, 18, 8)
            };

            _pinnedPanel = new WrapPanel
            {
                Orientation = Orientation.Horizontal,
                HorizontalAlignment = HorizontalAlignment.Left
            };

            _listPanel = new StackPanel
            {
                Orientation = Orientation.Vertical,
                Visibility = Visibility.Collapsed
            };

            var contentHost = new StackPanel();
            contentHost.Children.Add(_pinnedPanel);
            contentHost.Children.Add(_listPanel);
            _scrollViewer.Content = contentHost;

            Grid.SetRow(_scrollViewer, 2);
            rootGrid.Children.Add(_scrollViewer);

            // --- 4. FOOTER (USER + POWER) ---
            var footerBorder = new Border
            {
                Background = new SolidColorBrush(System.Windows.Media.Color.FromArgb(165, 11, 13, 18)),
                CornerRadius = new CornerRadius(0, 0, 16, 16),
                BorderBrush = new SolidColorBrush(System.Windows.Media.Color.FromArgb(30, 255, 255, 255)),
                BorderThickness = new Thickness(0, 1, 0, 0),
                Padding = new Thickness(26, 12, 26, 12)
            };

            var footerGrid = new Grid();
            footerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            footerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var userStack = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            var avatar = new Border
            {
                Width = 30,
                Height = 30,
                CornerRadius = new CornerRadius(15),
                Background = new SolidColorBrush(System.Windows.Media.Color.FromRgb(245, 209, 66)),
                Margin = new Thickness(0, 0, 10, 0),
                Child = new TextBlock
                {
                    Text = Environment.UserName.Substring(0, 1).ToUpper(),
                    Foreground = System.Windows.Media.Brushes.Black,
                    FontWeight = FontWeights.Bold,
                    FontSize = 14,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center
                }
            };
            var userText = new TextBlock
            {
                Text = Environment.UserName,
                Foreground = System.Windows.Media.Brushes.White,
                FontSize = 13,
                FontWeight = FontWeights.SemiBold,
                VerticalAlignment = VerticalAlignment.Center
            };
            userStack.Children.Add(avatar);
            userStack.Children.Add(userText);
            Grid.SetColumn(userStack, 0);

            var powerStack = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            powerStack.Children.Add(CreateFooterIconButton("\uE713", "Configuracion", () => Launch("ms-settings:", "")));
            powerStack.Children.Add(CreateFooterIconButton("\uE895", "Windows Update", () => Launch("ms-settings:windowsupdate", "")));
            powerStack.Children.Add(CreateFooterIconButton("\uE72E", "Bloquear PC", () => Launch("rundll32.exe", "user32.dll,LockWorkStation")));
            powerStack.Children.Add(CreateFooterIconButton("\uE777", "Reiniciar", () => Launch("shutdown.exe", "/r /t 0")));
            powerStack.Children.Add(CreateFooterIconButton("\uE7E8", "Apagar", () => Launch("shutdown.exe", "/s /t 0"), true));
            Grid.SetColumn(powerStack, 1);

            footerGrid.Children.Add(userStack);
            footerGrid.Children.Add(powerStack);
            footerBorder.Child = footerGrid;

            Grid.SetRow(footerBorder, 3);
            rootGrid.Children.Add(footerBorder);

            _mainBorder.Child = rootGrid;
            Content = _mainBorder;
        }

        private Button CreatePillButton(string text)
        {
            var btn = new Button
            {
                Content = text,
                Foreground = new SolidColorBrush(System.Windows.Media.Color.FromRgb(230, 234, 244)),
                Background = new SolidColorBrush(System.Windows.Media.Color.FromArgb(40, 255, 255, 255)),
                BorderThickness = new Thickness(0),
                Padding = new Thickness(12, 5, 12, 5),
                FontSize = 12,
                Cursor = Cursors.Hand
            };
            var template = new ControlTemplate(typeof(Button));
            var borderFactory = new FrameworkElementFactory(typeof(Border));
            borderFactory.SetValue(Border.CornerRadiusProperty, new CornerRadius(8));
            borderFactory.SetBinding(Border.BackgroundProperty, new System.Windows.Data.Binding("Background") { RelativeSource = new System.Windows.Data.RelativeSource(System.Windows.Data.RelativeSourceMode.TemplatedParent) });
            borderFactory.SetBinding(Border.PaddingProperty, new System.Windows.Data.Binding("Padding") { RelativeSource = new System.Windows.Data.RelativeSource(System.Windows.Data.RelativeSourceMode.TemplatedParent) });
            var cp = new FrameworkElementFactory(typeof(ContentPresenter));
            cp.SetValue(ContentPresenter.HorizontalAlignmentProperty, HorizontalAlignment.Center);
            cp.SetValue(ContentPresenter.VerticalAlignmentProperty, VerticalAlignment.Center);
            borderFactory.AppendChild(cp);
            template.VisualTree = borderFactory;
            btn.Template = template;
            btn.MouseEnter += (s, e) => btn.Background = new SolidColorBrush(System.Windows.Media.Color.FromArgb(70, 245, 209, 66));
            btn.MouseLeave += (s, e) => btn.Background = new SolidColorBrush(System.Windows.Media.Color.FromArgb(40, 255, 255, 255));
            return btn;
        }

        private Button CreateFooterIconButton(string glyph, string tooltip, Action onClick, bool isDanger = false)
        {
            var btn = new Button
            {
                Content = glyph,
                ToolTip = tooltip,
                FontFamily = new System.Windows.Media.FontFamily("Segoe MDL2 Assets"),
                FontSize = 15,
                Foreground = System.Windows.Media.Brushes.White,
                Background = System.Windows.Media.Brushes.Transparent,
                BorderThickness = new Thickness(0),
                Width = 34,
                Height = 34,
                Margin = new Thickness(4, 0, 0, 0),
                Cursor = Cursors.Hand
            };
            var template = new ControlTemplate(typeof(Button));
            var borderFactory = new FrameworkElementFactory(typeof(Border));
            borderFactory.SetValue(Border.CornerRadiusProperty, new CornerRadius(8));
            borderFactory.SetBinding(Border.BackgroundProperty, new System.Windows.Data.Binding("Background") { RelativeSource = new System.Windows.Data.RelativeSource(System.Windows.Data.RelativeSourceMode.TemplatedParent) });
            var cp = new FrameworkElementFactory(typeof(ContentPresenter));
            cp.SetValue(ContentPresenter.HorizontalAlignmentProperty, HorizontalAlignment.Center);
            cp.SetValue(ContentPresenter.VerticalAlignmentProperty, VerticalAlignment.Center);
            borderFactory.AppendChild(cp);
            template.VisualTree = borderFactory;
            btn.Template = template;
            btn.MouseEnter += (s, e) => btn.Background = isDanger
                ? new SolidColorBrush(System.Windows.Media.Color.FromArgb(190, 220, 53, 69))
                : new SolidColorBrush(System.Windows.Media.Color.FromArgb(55, 255, 255, 255));
            btn.MouseLeave += (s, e) => btn.Background = System.Windows.Media.Brushes.Transparent;
            btn.Click += (s, e) => onClick();
            return btn;
        }

        private void LoadPinnedNames()
        {
            _customPinnedNames.Clear();
            try
            {
                if (File.Exists(_pinnedFile))
                {
                    foreach (var line in File.ReadAllLines(_pinnedFile))
                    {
                        string n = line.Trim();
                        if (!string.IsNullOrEmpty(n)) _customPinnedNames.Add(n);
                    }
                }
            }
            catch { }
        }

        private void SavePinnedNames()
        {
            try
            {
                File.WriteAllLines(_pinnedFile, _pinnedApps.Select(a => a.Name).Distinct(StringComparer.OrdinalIgnoreCase).ToArray());
            }
            catch { }
        }

        private void CollectFilesSafe(string dir, string pattern, bool recursive, List<string> results)
        {
            try
            {
                results.AddRange(Directory.GetFiles(dir, pattern));
            }
            catch { }

            if (!recursive) return;
            try
            {
                foreach (var sub in Directory.GetDirectories(dir))
                {
                    CollectFilesSafe(sub, pattern, true, results);
                }
            }
            catch { }
        }

        private void LoadAllApps()
        {
            _allApps.Clear();
            _pinnedApps.Clear();

            string sysDir = Environment.GetFolderPath(Environment.SpecialFolder.System);
            string shell32 = Path.Combine(sysDir, "shell32.dll");
            string imageres = Path.Combine(sysDir, "imageres.dll");

            string winDir = Environment.GetFolderPath(Environment.SpecialFolder.Windows);
            string sysSettingsExe = Path.Combine(winDir, @"ImmersiveControlPanel\SystemSettings.exe");
            string explorerExe = Path.Combine(winDir, "explorer.exe");

            // 1. Built-in Windows Settings & System Shortcuts (Always findable in Spanish & English!)
            var systemShortcuts = new List<AppItem>
            {
                new AppItem { Name = "Windows Update", Subtitle = "Configuracion de actualizaciones", Target = "ms-settings:windowsupdate", Keywords = "windows update actualizar actualizaciones parche sistema", Icon = NativeMethods.GetSystemIcon(shell32, 238), IsPinned = true, IsSystem = true },
                new AppItem { Name = "Configuracion", Subtitle = "Ajustes de Windows", Target = "ms-settings:", Keywords = "configuracion settings ajustes sistema opciones", Icon = NativeMethods.GetFileIcon(sysSettingsExe) ?? NativeMethods.GetSystemIcon(shell32, 314), IsPinned = true, IsSystem = true },
                new AppItem { Name = "Explorador", Subtitle = "Archivos y carpetas", Target = "explorer.exe", Keywords = "explorador archivos carpetas este equipo explorer", Icon = NativeMethods.GetFileIcon(explorerExe), IsPinned = true, IsSystem = true },
                new AppItem { Name = "Admin. Tareas", Subtitle = "Rendimiento y procesos", Target = "taskmgr.exe", Keywords = "administrador tareas task manager procesos ram cpu", Icon = NativeMethods.GetFileIcon(Path.Combine(sysDir, "taskmgr.exe")), IsPinned = true, IsSystem = true },
                new AppItem { Name = "Panel de control", Subtitle = "Configuracion clasica", Target = "control.exe", Keywords = "panel control clasico programas desinstalar", Icon = NativeMethods.GetFileIcon(Path.Combine(sysDir, "control.exe")), IsSystem = true },
                new AppItem { Name = "Pantalla", Subtitle = "Resolucion y brillo", Target = "ms-settings:display", Keywords = "pantalla monitor resolucion brillo hz display", Icon = NativeMethods.GetSystemIcon(shell32, 15), IsSystem = true },
                new AppItem { Name = "Sonido", Subtitle = "Audio y microfono", Target = "ms-settings:sound", Keywords = "sonido audio volumen microfono auriculares sound", Icon = NativeMethods.GetSystemIcon(shell32, 168), IsSystem = true },
                new AppItem { Name = "Bluetooth y red", Subtitle = "Dispositivos y Wi-Fi", Target = "ms-settings:bluetooth", Keywords = "bluetooth dispositivos wifi internet red network", Icon = NativeMethods.GetSystemIcon(shell32, 17), IsSystem = true },
                new AppItem { Name = "Aplicaciones", Subtitle = "Desinstalar programas", Target = "ms-settings:appsfeatures", Keywords = "aplicaciones programas desinstalar instalar apps", Icon = NativeMethods.GetSystemIcon(shell32, 270), IsSystem = true },
                new AppItem { Name = "Terminal / CMD", Subtitle = "Simbolo del sistema", Target = "cmd.exe", Keywords = "cmd consola terminal powershell comandos", Icon = NativeMethods.GetFileIcon(Path.Combine(sysDir, "cmd.exe")), IsSystem = true },
                // --- Dispositivos, Mouse, Cursor, Teclado y Sistema ---
                new AppItem { Name = "Configuracion del mouse", Subtitle = "Velocidad, botones y rueda", Target = "ms-settings:mousetouchpad", Keywords = "mouse raton cursor puntero velocidad sensibilidad rueda touchpad", Icon = NativeMethods.GetFileIcon(sysSettingsExe), IsSystem = true },
                new AppItem { Name = "Propiedades del mouse", Subtitle = "Punteros y cursores (clasico)", Target = "main.cpl", Keywords = "mouse raton cursor puntero punteros cursores tema cambiar cursor velocidad", Icon = NativeMethods.GetFileIcon(Path.Combine(sysDir, "control.exe")), IsSystem = true },
                new AppItem { Name = "Tamano y color del cursor", Subtitle = "Accesibilidad de puntero", Target = "ms-settings:easeofaccess-mousepointer", Keywords = "cursor puntero tamano color mouse accesibilidad", Icon = NativeMethods.GetFileIcon(sysSettingsExe), IsSystem = true },
                new AppItem { Name = "Teclado", Subtitle = "Distribucion e idioma de teclado", Target = "ms-settings:keyboard", Keywords = "teclado keyboard teclas idioma escritura", Icon = NativeMethods.GetFileIcon(sysSettingsExe), IsSystem = true },
                new AppItem { Name = "Impresoras y escaneres", Subtitle = "Dispositivos de impresion", Target = "ms-settings:printers", Keywords = "impresora impresoras escaner printer dispositivos", Icon = NativeMethods.GetFileIcon(sysSettingsExe), IsSystem = true },
                new AppItem { Name = "Administrador de dispositivos", Subtitle = "Drivers y hardware", Target = "devmgmt.msc", Keywords = "administrador dispositivos drivers controladores hardware usb gpu cpu red audio", Icon = NativeMethods.GetSystemIcon(shell32, 271), IsSystem = true },
                new AppItem { Name = "Energia y suspension", Subtitle = "Plan de energia y pantalla", Target = "ms-settings:powersleep", Keywords = "energia bateria suspension apagar pantalla plan energia power", Icon = NativeMethods.GetFileIcon(sysSettingsExe), IsSystem = true },
                new AppItem { Name = "Almacenamiento", Subtitle = "Espacio en disco", Target = "ms-settings:storagesense", Keywords = "almacenamiento disco espacio ssd hdd limpiar storage", Icon = NativeMethods.GetFileIcon(sysSettingsExe), IsSystem = true },
                new AppItem { Name = "Personalizacion", Subtitle = "Fondo, colores, temas y barra", Target = "ms-settings:personalization", Keywords = "personalizacion fondo wallpaper colores tema temas barra tareas inicio", Icon = NativeMethods.GetFileIcon(sysSettingsExe), IsSystem = true },
                new AppItem { Name = "Barra de tareas", Subtitle = "Opciones de barra de tareas", Target = "ms-settings:taskbar", Keywords = "barra tareas taskbar iconos bandeja ocultar", Icon = NativeMethods.GetFileIcon(sysSettingsExe), IsSystem = true },
                new AppItem { Name = "Fecha y hora", Subtitle = "Zona horaria y reloj", Target = "ms-settings:dateandtime", Keywords = "fecha hora reloj zona horaria calendario", Icon = NativeMethods.GetFileIcon(sysSettingsExe), IsSystem = true },
                new AppItem { Name = "Idioma y region", Subtitle = "Idioma de Windows", Target = "ms-settings:regionlanguage", Keywords = "idioma region espanol ingles language", Icon = NativeMethods.GetFileIcon(sysSettingsExe), IsSystem = true },
                new AppItem { Name = "Notificaciones y acciones", Subtitle = "Alertas del sistema", Target = "ms-settings:notifications", Keywords = "notificaciones alertas avisos centro actividades", Icon = NativeMethods.GetFileIcon(sysSettingsExe), IsSystem = true },
                new AppItem { Name = "Red e Internet", Subtitle = "Wi-Fi, Ethernet y VPN", Target = "ms-settings:network", Keywords = "red internet wifi ethernet vpn proxy dns", Icon = NativeMethods.GetSystemIcon(shell32, 17), IsSystem = true },
                new AppItem { Name = "Privacidad y microfono", Subtitle = "Permisos de camara y mic", Target = "ms-settings:privacy-microphone", Keywords = "privacidad microfono camara permisos mic", Icon = NativeMethods.GetFileIcon(sysSettingsExe), IsSystem = true },
                new AppItem { Name = "Aplicaciones de inicio", Subtitle = "Programas al encender PC", Target = "ms-settings:startupapps", Keywords = "inicio arranque startup boot programas iniciar", Icon = NativeMethods.GetFileIcon(sysSettingsExe), IsSystem = true },
                new AppItem { Name = "Dispositivos de juego", Subtitle = "Mandos y controles USB", Target = "joy.cpl", Keywords = "mando control joystick gamepad usb dispositivos juego", Icon = NativeMethods.GetFileIcon(Path.Combine(sysDir, "control.exe")), IsSystem = true },
                new AppItem { Name = "Servicios", Subtitle = "Servicios de Windows", Target = "services.msc", Keywords = "servicios services sistema segundo plano", Icon = NativeMethods.GetSystemIcon(shell32, 271), IsSystem = true },
                new AppItem { Name = "Editor del Registro", Subtitle = "Regedit", Target = "regedit.exe", Keywords = "registro regedit registry", Icon = NativeMethods.GetFileIcon(Path.Combine(winDir, "regedit.exe")), IsSystem = true },
                new AppItem { Name = "Ejecutar", Subtitle = "Abrir comando rapido", Target = "explorer.exe", Arguments = "shell:::{2559a1f3-21d7-11d4-bdaf-00c04f60b9f0}", Keywords = "ejecutar run comando", Icon = NativeMethods.GetSystemIcon(shell32, 24), IsSystem = true }
            };
            _allApps.AddRange(systemShortcuts);

            // 2. Scan Start Menu AND Desktop shortcuts (.lnk and Steam/Epic .url games)
            var scanTargets = new List<Tuple<string, SearchOption>>
            {
                Tuple.Create(Environment.GetFolderPath(Environment.SpecialFolder.CommonDesktopDirectory), SearchOption.TopDirectoryOnly),
                Tuple.Create(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), SearchOption.TopDirectoryOnly),
                Tuple.Create(Environment.GetFolderPath(Environment.SpecialFolder.CommonStartMenu), SearchOption.AllDirectories),
                Tuple.Create(Environment.GetFolderPath(Environment.SpecialFolder.StartMenu), SearchOption.AllDirectories)
            };

            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var s in systemShortcuts) seen.Add(s.Name);

            string[] favoriteNames = { "VALORANT", "Counter-Strike 2", "Fortnite", "Rocket League", "Spotify", "Discord", "Steam", "Epic Games", "Riot Client", "Brave", "Microsoft Edge", "Antigravity", "Wallpaper Engine", "Gta San Andreas" };

            foreach (var target in scanTargets)
            {
                string dir = target.Item1;
                SearchOption opt = target.Item2;
                if (string.IsNullOrEmpty(dir) || !Directory.Exists(dir)) continue;

                foreach (var pattern in new[] { "*.lnk", "*.url" })
                {
                    var files = new List<string>();
                    CollectFilesSafe(dir, pattern, opt == SearchOption.AllDirectories, files);
                    foreach (var file in files)
                    {
                        try
                        {
                            string name = Path.GetFileNameWithoutExtension(file).Replace(" - Acceso directo", "").Trim();
                            if (name.IndexOf("Uninstall", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                name.IndexOf("Desinstalar", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                name.IndexOf("ReadMe", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                name.IndexOf("Guide", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                name.IndexOf("Forums", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                name.IndexOf("Flow.Launcher", StringComparison.OrdinalIgnoreCase) >= 0) continue;

                            if (pattern == "*.url")
                            {
                                // Only include real game/app URLs (steam://, com.epicgames, etc.), skip web bookmarks
                                string content = "";
                                try { content = File.ReadAllText(file); } catch { }
                                if (content.IndexOf("http://", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                    content.IndexOf("https://", StringComparison.OrdinalIgnoreCase) >= 0) continue;
                            }

                            if (!seen.Add(name)) continue;

                            bool isFav = favoriteNames.Any(f => name.IndexOf(f, StringComparison.OrdinalIgnoreCase) >= 0);
                            _allApps.Add(new AppItem
                            {
                                Name = name,
                                Subtitle = pattern == "*.url" ? "Juego" : "Aplicacion",
                                Target = file,
                                Keywords = name.ToLowerInvariant(),
                                Icon = NativeMethods.GetFileIcon(file),
                                IsPinned = isFav
                            });
                        }
                        catch { }
                    }
                }
            }

            // 3. Scan Windows Start Apps / Microsoft Store (UWP/AppX: Spotify, Calculator, Store, Photos, Camera, etc.) with REAL PNG icons
            try
            {
                string psCmd = @"
[Console]::OutputEncoding = [System.Text.Encoding]::UTF8;
$pkgs = @{};
Get-AppxPackage -ErrorAction SilentlyContinue | ForEach-Object {
    if ($_.PackageFamilyName -and $_.InstallLocation) { $pkgs[$_.PackageFamilyName] = $_.InstallLocation }
};
Get-StartApps | ForEach-Object {
    $appId = $_.AppID;
    $icon = '';
    if ($appId -match '^([^!]+)!') {
        $pfn = $matches[1];
        if ($pkgs.ContainsKey($pfn)) {
            $loc = $pkgs[$pfn];
            $found = Get-ChildItem -Path $loc -Recurse -File -Include '*44x44*.png','*StoreLogo*.png','*Square150x150*.png' -ErrorAction SilentlyContinue |
                     Where-Object { $_.Name -notmatch 'targetsize|altform|contrast' } |
                     Sort-Object { if ($_.Name -match 'scale-200') { 0 } elseif ($_.Name -match 'scale-150') { 1 } elseif ($_.Name -match 'scale-125') { 2 } elseif ($_.Name -match 'scale-100') { 3 } else { 4 } } |
                     Select-Object -First 1;
            if ($found) { $icon = $found.FullName }
        }
    } elseif ($appId -match '^\{([0-9A-Fa-f\-]+)\}\\(.+)$') {
        $guid = $matches[1];
        $rel = $matches[2];
        $base = '';
        if ($guid -eq '6D809377-6AF0-444B-8957-A3773F02200E') { $base = $env:ProgramFiles }
        elseif ($guid -eq '7C5A40EF-A0FB-4BFC-874A-C0F2E0B9FA8E') { $base = ${env:ProgramFiles(x86)} }
        elseif ($guid -eq '1AC14E77-02E7-4E5D-B744-2EB1AE5198B7') { $base = [Environment]::GetFolderPath('System') }
        elseif ($guid -eq 'F38BF404-1D43-42F2-9305-67DE0B28FC23') { $base = $env:WINDIR }
        if ($base -and (Test-Path (Join-Path $base $rel))) { $icon = Join-Path $base $rel }
    } elseif ($appId -match '^[A-Za-z]:\\' -and (Test-Path $appId)) {
        $icon = $appId;
    }
    $_.Name + '|' + $appId + '|' + $icon
}";
                var psi = new ProcessStartInfo
                {
                    FileName = "powershell.exe",
                    Arguments = "-NoProfile -WindowStyle Hidden -Command \"" + psCmd.Replace("\"", "\\\"").Replace("\r", " ").Replace("\n", " ") + "\"",
                    RedirectStandardOutput = true,
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    StandardOutputEncoding = System.Text.Encoding.UTF8
                };
                using (var proc = Process.Start(psi))
                {
                    if (proc != null)
                    {
                        string output = proc.StandardOutput.ReadToEnd();
                        proc.WaitForExit(8000);
                        foreach (var rawLine in output.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries))
                        {
                            var parts = rawLine.Split('|');
                            if (parts.Length < 2) continue;
                            string name = parts[0].Trim();
                            string appId = parts[1].Trim();
                            string iconPath = parts.Length >= 3 ? parts[2].Trim() : "";
                            if (string.IsNullOrEmpty(name) || string.IsNullOrEmpty(appId)) continue;
                            if (name.IndexOf("Uninstall", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                name.IndexOf("Desinstalar", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                name.IndexOf("ReadMe", StringComparison.OrdinalIgnoreCase) >= 0) continue;
                            if (!seen.Add(name)) continue;

                            ImageSource iconImg = null;
                            if (!string.IsNullOrEmpty(iconPath) && File.Exists(iconPath))
                            {
                                if (iconPath.EndsWith(".png", StringComparison.OrdinalIgnoreCase))
                                {
                                    try
                                    {
                                        var bmp = new BitmapImage();
                                        bmp.BeginInit();
                                        bmp.UriSource = new Uri(iconPath, UriKind.Absolute);
                                        bmp.CacheOption = BitmapCacheOption.OnLoad;
                                        bmp.DecodePixelWidth = 48;
                                        bmp.EndInit();
                                        bmp.Freeze();
                                        iconImg = bmp;
                                    }
                                    catch { }
                                }
                                else
                                {
                                    iconImg = NativeMethods.GetFileIcon(iconPath);
                                }
                            }
                            if (iconImg == null) iconImg = NativeMethods.GetSystemIcon(imageres, 15);

                            bool isFav = favoriteNames.Any(f => name.IndexOf(f, StringComparison.OrdinalIgnoreCase) >= 0);
                            _allApps.Add(new AppItem
                            {
                                Name = name,
                                Subtitle = "Aplicacion de Windows",
                                Target = "explorer.exe",
                                Arguments = "shell:AppsFolder\\" + appId,
                                Keywords = name.ToLowerInvariant() + " " + appId.ToLowerInvariant(),
                                Icon = iconImg,
                                IsPinned = isFav
                            });
                        }
                    }
                }
            }
            catch { }

            _allApps = _allApps.OrderBy(a => a.Name).ToList();
            if (_customPinnedNames.Count > 0)
            {
                foreach (var a in _allApps) a.IsPinned = _customPinnedNames.Contains(a.Name);
                _pinnedApps = _allApps.Where(a => a.IsPinned).Take(24).ToList();
            }
            else
            {
                _pinnedApps = _allApps.Where(a => a.IsPinned).Take(18).ToList();
                foreach (var a in _pinnedApps) _customPinnedNames.Add(a.Name);
            }
        }

        private void RenderPinned()
        {
            _showingAllApps = false;
            _sectionTitle.Text = "Anclados";
            _toggleAllBtn.Content = "Todas las aplicaciones  >";
            _toggleAllBtn.Visibility = Visibility.Visible;
            _listPanel.Visibility = Visibility.Collapsed;
            _pinnedPanel.Visibility = Visibility.Visible;
            _pinnedPanel.Children.Clear();
            _currentResults = _pinnedApps;

            foreach (var item in _pinnedApps)
            {
                _pinnedPanel.Children.Add(CreateTile(item));
            }
        }

        private void RenderAllAppsList()
        {
            _showingAllApps = true;
            _sectionTitle.Text = "Todas las aplicaciones (" + _allApps.Count + ")";
            _toggleAllBtn.Content = "<  Volver a Anclados";
            _toggleAllBtn.Visibility = Visibility.Visible;
            _pinnedPanel.Visibility = Visibility.Collapsed;
            _listPanel.Visibility = Visibility.Visible;
            _listPanel.Children.Clear();
            _currentResults = _allApps;

            foreach (var item in _allApps)
            {
                _listPanel.Children.Add(CreateListRow(item, false));
            }
            _scrollViewer.ScrollToTop();
        }

        private void OnSearchTextChanged(object sender, TextChangedEventArgs e)
        {
            string q = (_searchBox.Text ?? "").Trim();
            _placeholderText.Visibility = string.IsNullOrEmpty(q) ? Visibility.Visible : Visibility.Collapsed;

            if (string.IsNullOrEmpty(q))
            {
                RenderPinned();
                return;
            }

            string qLow = q.ToLowerInvariant();
            var matches = _allApps
                .Where(a => a.Name.ToLowerInvariant().Contains(qLow) || (a.Keywords != null && a.Keywords.Contains(qLow)))
                .OrderByDescending(a => a.Name.ToLowerInvariant().StartsWith(qLow))
                .ThenByDescending(a => a.IsSystem)
                .ThenBy(a => a.Name)
                .Take(12)
                .ToList();

            // Also search user documents/files (Word, PDF, Excel, TXT, images, archives) in Documents, Desktop, Downloads
            if (qLow.Length >= 2)
            {
                var docMatches = SearchUserFiles(qLow, 10);
                matches.AddRange(docMatches);
            }

            _sectionTitle.Text = matches.Count > 0 ? "Resultados para \"" + q + "\"" : "Sin resultados para \"" + q + "\"";
            _toggleAllBtn.Visibility = Visibility.Collapsed;
            _pinnedPanel.Visibility = Visibility.Collapsed;
            _listPanel.Visibility = Visibility.Visible;
            _listPanel.Children.Clear();
            _currentResults = matches;

            for (int i = 0; i < matches.Count; i++)
            {
                _listPanel.Children.Add(CreateListRow(matches[i], i == 0));
            }
            _scrollViewer.ScrollToTop();
        }

        private List<AppItem> SearchUserFiles(string queryLower, int maxResults)
        {
            var found = new List<AppItem>();
            var roots = new List<Tuple<string, string>>();
            roots.Add(Tuple.Create(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "Documentos"));
            roots.Add(Tuple.Create(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "Escritorio"));
            roots.Add(Tuple.Create(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads"), "Descargas"));

            // Also include OneDrive folders (Word, Excel, PowerPoint, PDF, etc.)
            string oneDrive = Environment.GetEnvironmentVariable("OneDrive");
            if (string.IsNullOrEmpty(oneDrive))
                oneDrive = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "OneDrive");
            if (Directory.Exists(oneDrive))
                roots.Add(Tuple.Create(oneDrive, "OneDrive"));

            var visited = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var r in roots)
            {
                if (found.Count >= maxResults || !Directory.Exists(r.Item1)) continue;
                if (!visited.Add(r.Item1)) continue;
                SearchFolderShallow(r.Item1, r.Item2, queryLower, 3, found, maxResults);
            }
            return found;
        }

        private void SearchFolderShallow(string dir, string rootLabel, string queryLower, int depth, List<AppItem> found, int maxResults)
        {
            if (found.Count >= maxResults || depth < 0) return;
            try
            {
                foreach (var file in Directory.GetFiles(dir))
                {
                    if (found.Count >= maxResults) return;
                    string ext = Path.GetExtension(file).ToLowerInvariant();
                    if (ext == ".lnk" || ext == ".url" || ext == ".ini" || ext == ".tmp" || ext == ".exe" || ext == ".dll") continue;
                    string name = Path.GetFileName(file);
                    if (name.ToLowerInvariant().Contains(queryLower))
                    {
                        string kind = (ext == ".docx" || ext == ".doc") ? "Word"
                            : (ext == ".xlsx" || ext == ".xls" || ext == ".csv") ? "Excel"
                            : (ext == ".pptx" || ext == ".ppt") ? "PowerPoint"
                            : (ext == ".pdf") ? "PDF"
                            : (ext == ".txt" || ext == ".md") ? "Texto"
                            : "Archivo";
                        found.Add(new AppItem
                        {
                            Name = name,
                            Subtitle = kind + "  •  " + rootLabel,
                            Target = file,
                            Keywords = name.ToLowerInvariant(),
                            Icon = NativeMethods.GetFileIcon(file)
                        });
                    }
                }
                if (depth > 0)
                {
                    foreach (var sub in Directory.GetDirectories(dir))
                    {
                        if (found.Count >= maxResults) return;
                        string subName = Path.GetFileName(sub);
                        if (subName.StartsWith(".") || subName.Equals("node_modules", StringComparison.OrdinalIgnoreCase)) continue;
                        SearchFolderShallow(sub, rootLabel, queryLower, depth - 1, found, maxResults);
                    }
                }
            }
            catch { }
        }

        private Border CreateTile(AppItem item)
        {
            var tile = new Border
            {
                Width = 96,
                Height = 92,
                CornerRadius = new CornerRadius(10),
                Margin = new Thickness(4),
                Background = System.Windows.Media.Brushes.Transparent,
                Cursor = Cursors.Hand
            };

            var stack = new StackPanel
            {
                VerticalAlignment = VerticalAlignment.Center,
                HorizontalAlignment = HorizontalAlignment.Center
            };

            if (item.Icon != null)
            {
                stack.Children.Add(new System.Windows.Controls.Image
                {
                    Source = item.Icon,
                    Width = 36,
                    Height = 36,
                    Margin = new Thickness(0, 0, 0, 8)
                });
            }
            else
            {
                stack.Children.Add(new TextBlock
                {
                    Text = "\uE74C",
                    FontFamily = new System.Windows.Media.FontFamily("Segoe MDL2 Assets"),
                    FontSize = 28,
                    Foreground = new SolidColorBrush(System.Windows.Media.Color.FromRgb(245, 209, 66)),
                    HorizontalAlignment = HorizontalAlignment.Center,
                    Margin = new Thickness(0, 0, 0, 8)
                });
            }

            stack.Children.Add(new TextBlock
            {
                Text = item.Name,
                Foreground = System.Windows.Media.Brushes.White,
                FontSize = 11.5,
                TextAlignment = TextAlignment.Center,
                TextTrimming = TextTrimming.CharacterEllipsis,
                MaxWidth = 86
            });

            tile.Child = stack;
            tile.ContextMenu = BuildContextMenu(item);
            tile.MouseEnter += (s, e) => tile.Background = new SolidColorBrush(System.Windows.Media.Color.FromArgb(45, 245, 209, 66));
            tile.MouseLeave += (s, e) => tile.Background = System.Windows.Media.Brushes.Transparent;
            tile.MouseLeftButtonUp += (s, e) => Launch(item.Target, item.Arguments);
            return tile;
        }

        private ContextMenu BuildContextMenu(AppItem item)
        {
            var cm = new ContextMenu
            {
                Background = new SolidColorBrush(System.Windows.Media.Color.FromRgb(22, 24, 32)),
                BorderBrush = new SolidColorBrush(System.Windows.Media.Color.FromArgb(90, 245, 209, 66)),
                BorderThickness = new Thickness(1),
                Foreground = System.Windows.Media.Brushes.White
            };

            // Add a placeholder item so WPF opens the context menu immediately, then populate lazily on Opened
            var placeholder = new MenuItem { Header = "Abrir", Foreground = System.Windows.Media.Brushes.White };
            placeholder.Click += (s, e) => Launch(item.Target, item.Arguments);
            cm.Items.Add(placeholder);

            bool populated = false;
            cm.Opened += (sender, args) =>
            {
                if (populated) return;
                populated = true;

                // Pin / Unpin option (persisted in pinned.txt)
                var pinItem = new MenuItem
                {
                    Header = item.IsPinned ? "Quitar de Anclados" : "Anclar al inicio",
                    Foreground = System.Windows.Media.Brushes.White
                };
                pinItem.Click += (s, e) =>
                {
                    if (item.IsPinned)
                    {
                        item.IsPinned = false;
                        _customPinnedNames.Remove(item.Name);
                        _pinnedApps.RemoveAll(a => string.Equals(a.Name, item.Name, StringComparison.OrdinalIgnoreCase));
                    }
                    else
                    {
                        item.IsPinned = true;
                        _customPinnedNames.Add(item.Name);
                        if (!_pinnedApps.Any(a => string.Equals(a.Name, item.Name, StringComparison.OrdinalIgnoreCase)))
                            _pinnedApps.Add(item);
                    }
                    SavePinnedNames();
                    if (!_showingAllApps && string.IsNullOrEmpty((_searchBox.Text ?? "").Trim()))
                        RenderPinned();
                };
                cm.Items.Add(pinItem);

                string resolvedPath = null;
                if (!string.IsNullOrEmpty(item.Target) && File.Exists(item.Target) &&
                    (string.IsNullOrEmpty(item.Arguments) || !item.Arguments.StartsWith("shell:AppsFolder", StringComparison.OrdinalIgnoreCase)))
                {
                    resolvedPath = item.Target;
                }
                else if (!string.IsNullOrEmpty(item.Arguments) && item.Arguments.StartsWith("shell:AppsFolder", StringComparison.OrdinalIgnoreCase))
                {
                    resolvedPath = FindStartMenuShortcut(item.Name);
                }

                if (!string.IsNullOrEmpty(resolvedPath))
                {
                    string ext = Path.GetExtension(resolvedPath).ToLowerInvariant();
                    if (ext == ".exe" || ext == ".lnk" || ext == ".cmd" || ext == ".bat")
                    {
                        var adminItem = new MenuItem { Header = "Ejecutar como administrador", Foreground = System.Windows.Media.Brushes.White };
                        adminItem.Click += (s, e) =>
                        {
                            HideMenu();
                            try
                            {
                                Process.Start(new ProcessStartInfo
                                {
                                    FileName = resolvedPath,
                                    Verb = "runas",
                                    UseShellExecute = true
                                });
                            }
                            catch { }
                        };
                        cm.Items.Add(adminItem);
                    }

                    var locItem = new MenuItem { Header = "Abrir ubicación del archivo", Foreground = System.Windows.Media.Brushes.White };
                    locItem.Click += (s, e) =>
                    {
                        HideMenu();
                        try
                        {
                            Process.Start(new ProcessStartInfo
                            {
                                FileName = "explorer.exe",
                                Arguments = "/select,\"" + resolvedPath + "\"",
                                UseShellExecute = true
                            });
                        }
                        catch { }
                    };
                    cm.Items.Add(locItem);

                    var copyItem = new MenuItem { Header = "Copiar ruta", Foreground = System.Windows.Media.Brushes.White };
                    copyItem.Click += (s, e) =>
                    {
                        try { Clipboard.SetText(resolvedPath); } catch { }
                    };
                    cm.Items.Add(copyItem);
                }
            };

            return cm;
        }

        private string FindStartMenuShortcut(string appName)
        {
            if (string.IsNullOrWhiteSpace(appName)) return null;
            var dirs = new[]
            {
                Environment.GetFolderPath(Environment.SpecialFolder.CommonStartMenu),
                Environment.GetFolderPath(Environment.SpecialFolder.StartMenu),
                Environment.GetFolderPath(Environment.SpecialFolder.CommonDesktopDirectory),
                Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory)
            };
            foreach (var dir in dirs)
            {
                if (string.IsNullOrEmpty(dir) || !Directory.Exists(dir)) continue;
                try
                {
                    foreach (var pattern in new[] { "*.lnk", "*.url" })
                    {
                        foreach (var file in Directory.GetFiles(dir, pattern, SearchOption.AllDirectories))
                        {
                            if (string.Equals(Path.GetFileNameWithoutExtension(file), appName, StringComparison.OrdinalIgnoreCase))
                                return file;
                        }
                    }
                }
                catch { }
            }
            return null;
        }

        private Border CreateListRow(AppItem item, bool isFirst)
        {
            var row = new Border
            {
                CornerRadius = new CornerRadius(10),
                Margin = new Thickness(4, 2, 4, 2),
                Padding = new Thickness(12, 8, 12, 8),
                Background = isFirst
                    ? new SolidColorBrush(System.Windows.Media.Color.FromArgb(50, 245, 209, 66))
                    : System.Windows.Media.Brushes.Transparent,
                Cursor = Cursors.Hand
            };

            var grid = new Grid();
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            if (item.Icon != null)
            {
                var img = new System.Windows.Controls.Image { Source = item.Icon, Width = 28, Height = 28, Margin = new Thickness(0, 0, 12, 0) };
                Grid.SetColumn(img, 0);
                grid.Children.Add(img);
            }

            var textStack = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            textStack.Children.Add(new TextBlock { Text = item.Name, Foreground = System.Windows.Media.Brushes.White, FontSize = 13.5, FontWeight = FontWeights.SemiBold });
            textStack.Children.Add(new TextBlock { Text = item.Subtitle ?? "Aplicacion", Foreground = new SolidColorBrush(System.Windows.Media.Color.FromArgb(150, 200, 208, 224)), FontSize = 11.5 });
            Grid.SetColumn(textStack, 1);
            grid.Children.Add(textStack);

            row.Child = grid;
            row.ContextMenu = BuildContextMenu(item);
            row.MouseEnter += (s, e) => row.Background = new SolidColorBrush(System.Windows.Media.Color.FromArgb(55, 245, 209, 66));
            row.MouseLeave += (s, e) => row.Background = isFirst
                ? new SolidColorBrush(System.Windows.Media.Color.FromArgb(50, 245, 209, 66))
                : System.Windows.Media.Brushes.Transparent;
            row.MouseLeftButtonUp += (s, e) => Launch(item.Target, item.Arguments);
            return row;
        }

        private void OnWindowKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Escape)
            {
                HideMenu();
            }
            else if (e.Key == Key.Enter && _currentResults.Count > 0)
            {
                Launch(_currentResults[0].Target, _currentResults[0].Arguments);
            }
        }

        private void Launch(string target, string args)
        {
            HideMenu();
            try
            {
                var psi = new ProcessStartInfo
                {
                    FileName = target,
                    Arguments = args ?? "",
                    UseShellExecute = true
                };
                Process.Start(psi);
            }
            catch { }
        }

        public void ToggleMenu()
        {
            if (Visibility == Visibility.Visible && !_isClosingAnim)
            {
                HideMenu();
            }
            else
            {
                if ((DateTime.Now - _lastHideTime).TotalMilliseconds < 180) return;
                ShowMenu();
            }
        }

        public void ShowMenu()
        {
            _isClosingAnim = false;
            var workArea = SystemParameters.WorkArea;
            Left = (SystemParameters.PrimaryScreenWidth - Width) / 2.0;
            Top = workArea.Bottom - Height - 6;

            _searchBox.Text = "";
            RenderPinned();

            Opacity = 0;
            _slideTransform.Y = 22;
            Show();
            NativeMethods.EnableBlur(this);
            Activate();
            NativeMethods.SetForegroundWindow(new WindowInteropHelper(this).Handle);
            _searchBox.Focus();

            var fade = new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(160));
            var slide = new DoubleAnimation(22, 0, TimeSpan.FromMilliseconds(190))
            {
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
            };
            BeginAnimation(OpacityProperty, fade);
            _slideTransform.BeginAnimation(TranslateTransform.YProperty, slide);
        }

        public void HideMenu()
        {
            if (Visibility != Visibility.Visible || _isClosingAnim) return;
            _isClosingAnim = true;
            _lastHideTime = DateTime.Now;

            var fade = new DoubleAnimation(1, 0, TimeSpan.FromMilliseconds(110));
            fade.Completed += (s, e) =>
            {
                Hide();
                _isClosingAnim = false;
            };
            BeginAnimation(OpacityProperty, fade);
        }
    }

    // --- Windows CoreAudio Peak Meter (Zero-RAM Sound Standby Detector) ---
    [ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")]
    internal class MMDeviceEnumeratorComObject { }

    [Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface IMMDeviceEnumerator
    {
        int EnumAudioEndpoints(int dataFlow, int dwStateMask, out IntPtr ppDevices);
        int GetDefaultAudioEndpoint(int dataFlow, int role, out IMMDevice ppDevice);
    }

    [Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface IMMDevice
    {
        int Activate(ref Guid iid, int dwClsCtx, IntPtr pActivationParams, [MarshalAs(UnmanagedType.IUnknown)] out object ppInterface);
    }

    [Guid("C02216F6-8C67-4B5B-9D00-D008E73E0064"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface IAudioMeterInformation
    {
        int GetPeakValue(out float pfPeak);
    }

    [Guid("0BD7A1BE-7A1A-44DB-8397-CC5392387B5E"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface IMMDeviceCollection
    {
        int GetCount(out uint pcDevices);
        int Item(uint nDevice, out IMMDevice ppDevice);
    }

    [Guid("886D8EEB-8CF2-4446-8D02-CDBA1DBDCF99"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface IPropertyStore
    {
        int GetCount(out uint cProps);
        int GetAt(uint iProp, out PropertyKey pkey);
        int GetValue(ref PropertyKey key, out PropVariant pv);
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct PropertyKey
    {
        public Guid fmtid;
        public uint pid;
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct PropVariant
    {
        public ushort vt;
        public ushort wReserved1;
        public ushort wReserved2;
        public ushort wReserved3;
        public IntPtr p;
        public int p2;
    }

    [Guid("5CDF2C82-841E-4546-9722-0CF74078229A"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface IAudioEndpointVolume
    {
        int RegisterControlChangeNotify(IntPtr pNotify);
        int UnregisterControlChangeNotify(IntPtr pNotify);
        int GetChannelCount(out uint pnChannelCount);
        int SetMasterVolumeLevel(float fLevelDB, ref Guid pguidEventContext);
        int SetMasterVolumeLevelScalar(float fLevel, ref Guid pguidEventContext);
        int GetMasterVolumeLevel(out float pfLevelDB);
        int GetMasterVolumeLevelScalar(out float pfLevel);
    }

    [Guid("F8679F50-850A-41CF-9C72-430F290290C8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface IPolicyConfig
    {
        [PreserveSig] int GetMixFormat([MarshalAs(UnmanagedType.LPWStr)] string pszDeviceName, out IntPtr ppFormat);
        [PreserveSig] int GetDeviceFormat([MarshalAs(UnmanagedType.LPWStr)] string pszDeviceName, bool bDefault, out IntPtr ppFormat);
        [PreserveSig] int ResetDeviceFormat([MarshalAs(UnmanagedType.LPWStr)] string pszDeviceName);
        [PreserveSig] int SetDeviceFormat([MarshalAs(UnmanagedType.LPWStr)] string pszDeviceName, IntPtr pEndpointFormat, IntPtr mixFormat);
        [PreserveSig] int GetProcessingPeriod([MarshalAs(UnmanagedType.LPWStr)] string pszDeviceName, bool bDefault, IntPtr pmftDefaultPeriod, IntPtr pmftMinimumPeriod);
        [PreserveSig] int SetProcessingPeriod([MarshalAs(UnmanagedType.LPWStr)] string pszDeviceName, IntPtr pmftPeriod);
        [PreserveSig] int GetShareMode([MarshalAs(UnmanagedType.LPWStr)] string pszDeviceName, IntPtr pMode);
        [PreserveSig] int SetShareMode([MarshalAs(UnmanagedType.LPWStr)] string pszDeviceName, IntPtr mode);
        [PreserveSig] int GetPropertyValue([MarshalAs(UnmanagedType.LPWStr)] string pszDeviceName, bool bFxStore, IntPtr key, IntPtr pv);
        [PreserveSig] int SetPropertyValue([MarshalAs(UnmanagedType.LPWStr)] string pszDeviceName, bool bFxStore, IntPtr key, IntPtr pv);
        [PreserveSig] int SetDefaultEndpoint([MarshalAs(UnmanagedType.LPWStr)] string pszDeviceName, uint role);
        [PreserveSig] int SetEndpointVisibility([MarshalAs(UnmanagedType.LPWStr)] string pszDeviceName, bool bVisible);
    }

    [ComImport, Guid("870AF99C-171D-4F9E-AF0D-E63DF40C2BC9")]
    internal class PolicyConfigClientComObject { }

    [Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface IMMDeviceEx
    {
        int Activate(ref Guid iid, int dwClsCtx, IntPtr pActivationParams, [MarshalAs(UnmanagedType.IUnknown)] out object ppInterface);
        int OpenPropertyStore(int stgmAccess, out IPropertyStore ppProperties);
        int GetId([MarshalAs(UnmanagedType.LPWStr)] out string ppstrId);
        int GetState(out uint pdwState);
    }

    public class AudioOutputItem
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public bool IsDefault { get; set; }
    }

    public static class AudioDeviceHelper
    {
        public static float GetMasterVolume()
        {
            try
            {
                var enumerator = (IMMDeviceEnumerator)(new MMDeviceEnumeratorComObject());
                IMMDevice device;
                if (enumerator.GetDefaultAudioEndpoint(0, 1, out device) == 0 && device != null)
                {
                    Guid iid = new Guid("5CDF2C82-841E-4546-9722-0CF74078229A");
                    object obj;
                    if (device.Activate(ref iid, 23, IntPtr.Zero, out obj) == 0 && obj != null)
                    {
                        float level;
                        if (((IAudioEndpointVolume)obj).GetMasterVolumeLevelScalar(out level) == 0)
                            return level;
                    }
                }
            }
            catch { }
            return 0.5f;
        }

        public static void SetMasterVolume(float scalar)
        {
            try
            {
                if (scalar < 0f) scalar = 0f;
                if (scalar > 1f) scalar = 1f;
                var enumerator = (IMMDeviceEnumerator)(new MMDeviceEnumeratorComObject());
                IMMDevice device;
                if (enumerator.GetDefaultAudioEndpoint(0, 1, out device) == 0 && device != null)
                {
                    Guid iid = new Guid("5CDF2C82-841E-4546-9722-0CF74078229A");
                    object obj;
                    if (device.Activate(ref iid, 23, IntPtr.Zero, out obj) == 0 && obj != null)
                    {
                        Guid ctx = Guid.Empty;
                        ((IAudioEndpointVolume)obj).SetMasterVolumeLevelScalar(scalar, ref ctx);
                    }
                }
            }
            catch { }
        }

        public static List<AudioOutputItem> GetOutputDevices()
        {
            var result = new List<AudioOutputItem>();
            try
            {
                var enumerator = (IMMDeviceEnumerator)(new MMDeviceEnumeratorComObject());
                string defaultId = "";
                IMMDevice defDev;
                if (enumerator.GetDefaultAudioEndpoint(0, 1, out defDev) == 0 && defDev != null)
                {
                    ((IMMDeviceEx)defDev).GetId(out defaultId);
                }

                IntPtr colPtr;
                // eRender=0, DEVICE_STATE_ACTIVE=1
                if (enumerator.EnumAudioEndpoints(0, 1, out colPtr) == 0 && colPtr != IntPtr.Zero)
                {
                    var col = (IMMDeviceCollection)Marshal.GetObjectForIUnknown(colPtr);
                    uint count;
                    if (col.GetCount(out count) == 0)
                    {
                        var friendlyKey = new PropertyKey
                        {
                            fmtid = new Guid("A45C254E-DF1C-4EFD-8020-67D146A850E0"),
                            pid = 14
                        };
                        for (uint i = 0; i < count; i++)
                        {
                            IMMDevice dev;
                            if (col.Item(i, out dev) == 0 && dev != null)
                            {
                                var devEx = (IMMDeviceEx)dev;
                                string id;
                                devEx.GetId(out id);
                                string name = id;
                                IPropertyStore store;
                                if (devEx.OpenPropertyStore(0, out store) == 0 && store != null)
                                {
                                    PropVariant pv;
                                    if (store.GetValue(ref friendlyKey, out pv) == 0 && pv.vt == 31 && pv.p != IntPtr.Zero)
                                    {
                                        name = Marshal.PtrToStringUni(pv.p);
                                    }
                                }
                                result.Add(new AudioOutputItem
                                {
                                    Id = id,
                                    Name = name,
                                    IsDefault = string.Equals(id, defaultId, StringComparison.OrdinalIgnoreCase)
                                });
                            }
                        }
                    }
                    Marshal.Release(colPtr);
                }
            }
            catch { }
            return result;
        }

        public static void SetDefaultOutputDevice(string deviceId)
        {
            try
            {
                var policy = (IPolicyConfig)(new PolicyConfigClientComObject());
                policy.SetDefaultEndpoint(deviceId, 0); // eConsole
                policy.SetDefaultEndpoint(deviceId, 1); // eMultimedia
                policy.SetDefaultEndpoint(deviceId, 2); // eCommunications
            }
            catch (Exception ex)
            {
                try
                {
                    string log = Path.Combine(Path.GetDirectoryName(System.Reflection.Assembly.GetExecutingAssembly().Location), "audio_debug.log");
                    File.AppendAllText(log, DateTime.Now + " SetDefaultOutputDevice error: " + ex.Message + Environment.NewLine);
                }
                catch { }
            }
        }
    }

    public class FloatingMusicCapsule : Window
    {
        private TextBlock _titleText;
        private TextBlock _expTitleText;
        private TextBlock _expArtistText;
        private TextBlock _expSourceText;
        private TextBlock _expArtGlyph;
        private Border _expArtBorder;
        private string _lastCoverKey = "";
        private string _coverScript;
        private string _coverPath;
        private StackPanel _expandedPanel;
        private StackPanel _devicesPanel;
        private Slider _volumeSlider;
        private TextBlock _volumePctText;
        private Border _eqBar1;
        private Border _eqBar2;
        private Border _eqBar3;
        private TranslateTransform _capsuleSlide;
        private TranslateTransform _expandSlide;
        private Random _eqRng = new Random();
        private bool _updatingSlider = false;
        private bool _devicesExpanded = false;
        private Button _expandBtn;
        private Border _pill;
        private bool _isShowing = false;
        private bool _isExpanded = false;
        private string _posFile;

        public FloatingMusicCapsule()
        {
            SizeToContent = SizeToContent.WidthAndHeight;
            WindowStyle = WindowStyle.None;
            AllowsTransparency = true;
            Background = System.Windows.Media.Brushes.Transparent;
            Topmost = false;
            ShowActivated = false;
            ShowInTaskbar = false;
            ResizeMode = ResizeMode.NoResize;

            string appDir = Path.GetDirectoryName(System.Reflection.Assembly.GetExecutingAssembly().Location);
            _posFile = Path.Combine(appDir, "capsule_pos.txt");
            _coverScript = Path.Combine(appDir, "get_cover.ps1");
            _coverPath = Path.Combine(Path.GetTempPath(), "rayquaza_cover.png");
            LoadPosition();

            BuildUI();
            MouseLeftButtonDown += OnCapsuleMouseDown;
        }

        private void LoadPosition()
        {
            Left = (SystemParameters.PrimaryScreenWidth - 320) / 2.0;
            Top = 14;
            try
            {
                if (File.Exists(_posFile))
                {
                    var parts = File.ReadAllText(_posFile).Trim().Split(',');
                    double x, y;
                    if (parts.Length == 2 && double.TryParse(parts[0], out x) && double.TryParse(parts[1], out y))
                    {
                        if (x >= -200 && x < SystemParameters.VirtualScreenWidth - 60 &&
                            y >= 0 && y < SystemParameters.VirtualScreenHeight - 40)
                        {
                            Left = x;
                            Top = y;
                        }
                    }
                }
            }
            catch { }
        }

        private void SavePosition()
        {
            try { File.WriteAllText(_posFile, ((int)Left) + "," + ((int)Top)); } catch { }
        }

        private void OnCapsuleMouseDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ButtonState == MouseButtonState.Pressed)
            {
                try
                {
                    DragMove();
                    SavePosition();
                }
                catch { }
            }
        }

        private void BuildUI()
        {
            _capsuleSlide = new TranslateTransform(0, 0);
            _pill = new Border
            {
                CornerRadius = new CornerRadius(18),
                Background = new SolidColorBrush(System.Windows.Media.Color.FromArgb(228, 16, 18, 24)),
                BorderBrush = new SolidColorBrush(System.Windows.Media.Color.FromArgb(115, 245, 209, 66)),
                BorderThickness = new Thickness(1),
                Padding = new Thickness(10, 5, 10, 5),
                Margin = new Thickness(6),
                Cursor = Cursors.SizeAll,
                RenderTransform = _capsuleSlide,
                Effect = new DropShadowEffect
                {
                    Color = Colors.Black,
                    BlurRadius = 16,
                    ShadowDepth = 3,
                    Opacity = 0.60
                }
            };

            var root = new StackPanel { Orientation = Orientation.Vertical };

            // --- Compact draggable header row ---
            var row = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            row.Children.Add(MakeMediaBtn("\uE892", "Anterior", 0xB1));
            row.Children.Add(MakeMediaBtn("\uE768", "Play / Pausa", 0xB3, true));
            row.Children.Add(MakeMediaBtn("\uE893", "Siguiente", 0xB0));

            // Mini live 3-bar audio equalizer
            var eqPanel = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                VerticalAlignment = VerticalAlignment.Center,
                Height = 14,
                Margin = new Thickness(6, 0, 2, 0)
            };
            _eqBar1 = MakeEqBar();
            _eqBar2 = MakeEqBar();
            _eqBar3 = MakeEqBar();
            eqPanel.Children.Add(_eqBar1);
            eqPanel.Children.Add(_eqBar2);
            eqPanel.Children.Add(_eqBar3);
            row.Children.Add(eqPanel);

            _titleText = new TextBlock
            {
                Text = "Reproduciendo audio",
                Foreground = new SolidColorBrush(System.Windows.Media.Color.FromRgb(240, 242, 248)),
                FontFamily = new System.Windows.Media.FontFamily("Segoe UI Semibold"),
                FontSize = 12,
                MaxWidth = 210,
                TextTrimming = TextTrimming.CharacterEllipsis,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(6, 0, 6, 0)
            };
            row.Children.Add(_titleText);

            _expandBtn = MakeIconActionBtn("\uE70D", "Expandir panel", ToggleExpand);
            row.Children.Add(_expandBtn);

            root.Children.Add(row);

            // --- Expanded card (graphic media info + audio output shortcuts) ---
            _expandSlide = new TranslateTransform(0, 0);
            _expandedPanel = new StackPanel
            {
                Orientation = Orientation.Vertical,
                Visibility = Visibility.Collapsed,
                Margin = new Thickness(2, 10, 2, 10),
                Width = 340,
                RenderTransform = _expandSlide
            };

            // Separator
            _expandedPanel.Children.Add(new Border
            {
                Height = 1,
                Background = new SolidColorBrush(System.Windows.Media.Color.FromArgb(40, 255, 255, 255)),
                Margin = new Thickness(0, 0, 0, 12)
            });

            // Artwork + track metadata
            var cardGrid = new Grid();
            cardGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            cardGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            _expArtBorder = new Border
            {
                Width = 76,
                Height = 76,
                CornerRadius = new CornerRadius(12),
                Background = new SolidColorBrush(System.Windows.Media.Color.FromRgb(29, 185, 84)),
                Margin = new Thickness(0, 0, 14, 0),
                VerticalAlignment = VerticalAlignment.Center
            };
            _expArtGlyph = new TextBlock
            {
                Text = "\uE8D6",
                FontFamily = new System.Windows.Media.FontFamily("Segoe MDL2 Assets"),
                FontSize = 30,
                Foreground = System.Windows.Media.Brushes.Black,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };
            _expArtBorder.Child = _expArtGlyph;
            Grid.SetColumn(_expArtBorder, 0);
            cardGrid.Children.Add(_expArtBorder);

            var infoStack = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            _expTitleText = new TextBlock
            {
                Text = "Reproduciendo audio",
                Foreground = System.Windows.Media.Brushes.White,
                FontFamily = new System.Windows.Media.FontFamily("Segoe UI"),
                FontWeight = FontWeights.Bold,
                FontSize = 14,
                TextTrimming = TextTrimming.CharacterEllipsis
            };
            _expArtistText = new TextBlock
            {
                Text = "Audio del sistema",
                Foreground = new SolidColorBrush(System.Windows.Media.Color.FromArgb(185, 200, 208, 224)),
                FontFamily = new System.Windows.Media.FontFamily("Segoe UI"),
                FontSize = 12,
                TextTrimming = TextTrimming.CharacterEllipsis,
                Margin = new Thickness(0, 2, 0, 8)
            };

            var badgeAndControls = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            var sourceBadge = new Border
            {
                CornerRadius = new CornerRadius(6),
                Background = new SolidColorBrush(System.Windows.Media.Color.FromRgb(245, 209, 66)),
                Padding = new Thickness(8, 2, 8, 2),
                Margin = new Thickness(0, 0, 10, 0),
                VerticalAlignment = VerticalAlignment.Center
            };
            _expSourceText = new TextBlock
            {
                Text = "Audio",
                Foreground = System.Windows.Media.Brushes.Black,
                FontSize = 10.5,
                FontWeight = FontWeights.Bold
            };
            sourceBadge.Child = _expSourceText;
            badgeAndControls.Children.Add(sourceBadge);

            badgeAndControls.Children.Add(MakeMediaBtn("\uE892", "Anterior", 0xB1));
            badgeAndControls.Children.Add(MakeRoundPlayBtn());
            badgeAndControls.Children.Add(MakeMediaBtn("\uE893", "Siguiente", 0xB0));

            infoStack.Children.Add(_expTitleText);
            infoStack.Children.Add(_expArtistText);
            infoStack.Children.Add(badgeAndControls);
            Grid.SetColumn(infoStack, 1);
            cardGrid.Children.Add(infoStack);

            _expandedPanel.Children.Add(cardGrid);

            // Audio output quick shortcuts bar (inline device switcher + mixer)
            var audioBar = new Border
            {
                CornerRadius = new CornerRadius(10),
                Background = new SolidColorBrush(System.Windows.Media.Color.FromArgb(30, 255, 255, 255)),
                Padding = new Thickness(6, 5, 6, 5),
                Margin = new Thickness(0, 12, 0, 2)
            };
            var audioRow = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center };
            audioRow.Children.Add(MakeQuickChip("\uE7F5", "Salida de audio", ToggleDevicesList));
            audioRow.Children.Add(MakeQuickChip("\uE995", "Mezclador", () => OpenTarget("sndvol.exe")));
            audioBar.Child = audioRow;
            _expandedPanel.Children.Add(audioBar);

            // Inline audio output device picker
            _devicesPanel = new StackPanel
            {
                Orientation = Orientation.Vertical,
                Visibility = Visibility.Collapsed,
                Margin = new Thickness(0, 6, 0, 2)
            };
            _expandedPanel.Children.Add(_devicesPanel);

            // Inline master volume slider row
            var volGrid = new Grid { Margin = new Thickness(4, 10, 4, 2) };
            volGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            volGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            volGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var volIcon = new TextBlock
            {
                Text = "\uE767",
                FontFamily = new System.Windows.Media.FontFamily("Segoe MDL2 Assets"),
                FontSize = 14,
                Foreground = new SolidColorBrush(System.Windows.Media.Color.FromRgb(245, 209, 66)),
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 10, 0)
            };
            Grid.SetColumn(volIcon, 0);

            _volumeSlider = new Slider
            {
                Minimum = 0,
                Maximum = 100,
                Value = Math.Round(AudioDeviceHelper.GetMasterVolume() * 100),
                VerticalAlignment = VerticalAlignment.Center,
                Cursor = Cursors.Hand
            };
            _volumeSlider.ValueChanged += (s, e) =>
            {
                if (_updatingSlider) return;
                AudioDeviceHelper.SetMasterVolume((float)(e.NewValue / 100.0));
                if (_volumePctText != null) _volumePctText.Text = ((int)Math.Round(e.NewValue)) + "%";
            };
            Grid.SetColumn(_volumeSlider, 1);

            _volumePctText = new TextBlock
            {
                Text = ((int)Math.Round(_volumeSlider.Value)) + "%",
                Foreground = new SolidColorBrush(System.Windows.Media.Color.FromRgb(220, 224, 234)),
                FontSize = 11.5,
                Width = 34,
                TextAlignment = TextAlignment.Right,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(8, 0, 0, 0)
            };
            Grid.SetColumn(_volumePctText, 2);

            volGrid.Children.Add(volIcon);
            volGrid.Children.Add(_volumeSlider);
            volGrid.Children.Add(_volumePctText);
            _expandedPanel.Children.Add(volGrid);

            root.Children.Add(_expandedPanel);
            _pill.Child = root;
            Content = _pill;
        }

        private Border MakeEqBar()
        {
            return new Border
            {
                Width = 3,
                Height = 4,
                CornerRadius = new CornerRadius(1.5),
                Background = new SolidColorBrush(System.Windows.Media.Color.FromRgb(245, 209, 66)),
                VerticalAlignment = VerticalAlignment.Bottom,
                Margin = new Thickness(1, 0, 1, 1)
            };
        }

        public void UpdateEqualizer(float peak)
        {
            if (_eqBar1 == null || _eqBar2 == null || _eqBar3 == null) return;
            double level = Math.Min(1.0, peak * 2.2);
            AnimateBar(_eqBar1, 3 + level * (5 + _eqRng.NextDouble() * 6));
            AnimateBar(_eqBar2, 3 + level * (7 + _eqRng.NextDouble() * 5));
            AnimateBar(_eqBar3, 3 + level * (4 + _eqRng.NextDouble() * 7));
        }

        private void AnimateBar(Border bar, double targetHeight)
        {
            if (targetHeight > 14) targetHeight = 14;
            var anim = new DoubleAnimation(targetHeight, TimeSpan.FromMilliseconds(180))
            {
                EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut }
            };
            bar.BeginAnimation(FrameworkElement.HeightProperty, anim);
        }

        private void ToggleExpand()
        {
            _isExpanded = !_isExpanded;
            _expandBtn.Content = _isExpanded ? "\uE70E" : "\uE70D";
            _expandBtn.ToolTip = _isExpanded ? "Contraer panel" : "Expandir panel";
            if (_isExpanded)
            {
                SyncVolumeSlider();
                _expandedPanel.Opacity = 0;
                _expandSlide.Y = -8;
                _expandedPanel.Visibility = Visibility.Visible;
                _expandedPanel.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(180)));
                _expandSlide.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(-8, 0, TimeSpan.FromMilliseconds(200))
                {
                    EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
                });
            }
            else
            {
                _devicesExpanded = false;
                _devicesPanel.Visibility = Visibility.Collapsed;
                var fade = new DoubleAnimation(1, 0, TimeSpan.FromMilliseconds(120));
                fade.Completed += (s, e) => { if (!_isExpanded) _expandedPanel.Visibility = Visibility.Collapsed; };
                _expandedPanel.BeginAnimation(OpacityProperty, fade);
            }
        }

        private void SyncVolumeSlider()
        {
            try
            {
                _updatingSlider = true;
                double pct = Math.Round(AudioDeviceHelper.GetMasterVolume() * 100);
                _volumeSlider.Value = pct;
                _volumePctText.Text = ((int)pct) + "%";
            }
            catch { }
            finally { _updatingSlider = false; }
        }

        private void ToggleDevicesList()
        {
            _devicesExpanded = !_devicesExpanded;
            if (!_devicesExpanded)
            {
                _devicesPanel.Visibility = Visibility.Collapsed;
                return;
            }
            PopulateDevicesList();
            _devicesPanel.Visibility = Visibility.Visible;
        }

        private void PopulateDevicesList()
        {
            _devicesPanel.Children.Clear();
            var devices = AudioDeviceHelper.GetOutputDevices();
            foreach (var dev in devices)
            {
                string devId = dev.Id;
                bool isDef = dev.IsDefault;
                var row = new Border
                {
                    CornerRadius = new CornerRadius(8),
                    Margin = new Thickness(0, 2, 0, 2),
                    Padding = new Thickness(10, 6, 10, 6),
                    Background = isDef
                        ? new SolidColorBrush(System.Windows.Media.Color.FromArgb(55, 245, 209, 66))
                        : new SolidColorBrush(System.Windows.Media.Color.FromArgb(20, 255, 255, 255)),
                    Cursor = Cursors.Hand
                };
                var sp = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
                sp.Children.Add(new TextBlock
                {
                    Text = isDef ? "\uE73E" : "\uE7F5",
                    FontFamily = new System.Windows.Media.FontFamily("Segoe MDL2 Assets"),
                    FontSize = 12,
                    Foreground = isDef
                        ? new SolidColorBrush(System.Windows.Media.Color.FromRgb(245, 209, 66))
                        : new SolidColorBrush(System.Windows.Media.Color.FromArgb(180, 220, 224, 234)),
                    VerticalAlignment = VerticalAlignment.Center,
                    Margin = new Thickness(0, 0, 8, 0)
                });
                sp.Children.Add(new TextBlock
                {
                    Text = dev.Name,
                    Foreground = System.Windows.Media.Brushes.White,
                    FontSize = 11.5,
                    FontWeight = isDef ? FontWeights.SemiBold : FontWeights.Normal,
                    TextTrimming = TextTrimming.CharacterEllipsis,
                    MaxWidth = 285
                });
                row.Child = sp;
                row.MouseEnter += (s, e) => row.Background = new SolidColorBrush(System.Windows.Media.Color.FromArgb(75, 245, 209, 66));
                row.MouseLeave += (s, e) => row.Background = isDef
                    ? new SolidColorBrush(System.Windows.Media.Color.FromArgb(55, 245, 209, 66))
                    : new SolidColorBrush(System.Windows.Media.Color.FromArgb(20, 255, 255, 255));
                row.MouseLeftButtonDown += (s, e) =>
                {
                    e.Handled = true;
                    AudioDeviceHelper.SetDefaultOutputDevice(devId);
                    SyncVolumeSlider();
                    PopulateDevicesList();
                };
                _devicesPanel.Children.Add(row);
            }
        }

        private void OpenTarget(string target)
        {
            try { Process.Start(new ProcessStartInfo { FileName = target, UseShellExecute = true }); } catch { }
        }

        private Button MakeIconActionBtn(string glyph, string tip, Action onClick)
        {
            var btn = new Button
            {
                Content = glyph,
                ToolTip = tip,
                FontFamily = new System.Windows.Media.FontFamily("Segoe MDL2 Assets"),
                FontSize = 11,
                Foreground = new SolidColorBrush(System.Windows.Media.Color.FromRgb(220, 224, 234)),
                Background = System.Windows.Media.Brushes.Transparent,
                BorderThickness = new Thickness(0),
                Width = 24,
                Height = 24,
                Cursor = Cursors.Hand
            };
            var tpl = new ControlTemplate(typeof(Button));
            var b = new FrameworkElementFactory(typeof(Border));
            b.SetValue(Border.CornerRadiusProperty, new CornerRadius(12));
            b.SetBinding(Border.BackgroundProperty, new System.Windows.Data.Binding("Background") { RelativeSource = new System.Windows.Data.RelativeSource(System.Windows.Data.RelativeSourceMode.TemplatedParent) });
            var cp = new FrameworkElementFactory(typeof(ContentPresenter));
            cp.SetValue(ContentPresenter.HorizontalAlignmentProperty, HorizontalAlignment.Center);
            cp.SetValue(ContentPresenter.VerticalAlignmentProperty, VerticalAlignment.Center);
            b.AppendChild(cp);
            tpl.VisualTree = b;
            btn.Template = tpl;
            btn.MouseEnter += (s, e) => btn.Background = new SolidColorBrush(System.Windows.Media.Color.FromArgb(55, 245, 209, 66));
            btn.MouseLeave += (s, e) => btn.Background = System.Windows.Media.Brushes.Transparent;
            btn.Click += (s, e) => onClick();
            return btn;
        }

        private Button MakeRoundPlayBtn()
        {
            var btn = new Button
            {
                Content = "\uE768",
                ToolTip = "Play / Pausa",
                FontFamily = new System.Windows.Media.FontFamily("Segoe MDL2 Assets"),
                FontSize = 14,
                Foreground = System.Windows.Media.Brushes.Black,
                Background = new SolidColorBrush(System.Windows.Media.Color.FromRgb(245, 209, 66)),
                BorderThickness = new Thickness(0),
                Width = 34,
                Height = 34,
                Margin = new Thickness(4, 0, 4, 0),
                Cursor = Cursors.Hand
            };
            var tpl = new ControlTemplate(typeof(Button));
            var b = new FrameworkElementFactory(typeof(Border));
            b.SetValue(Border.CornerRadiusProperty, new CornerRadius(17));
            b.SetBinding(Border.BackgroundProperty, new System.Windows.Data.Binding("Background") { RelativeSource = new System.Windows.Data.RelativeSource(System.Windows.Data.RelativeSourceMode.TemplatedParent) });
            var cp = new FrameworkElementFactory(typeof(ContentPresenter));
            cp.SetValue(ContentPresenter.HorizontalAlignmentProperty, HorizontalAlignment.Center);
            cp.SetValue(ContentPresenter.VerticalAlignmentProperty, VerticalAlignment.Center);
            b.AppendChild(cp);
            tpl.VisualTree = b;
            btn.Template = tpl;
            btn.MouseEnter += (s, e) => btn.Background = new SolidColorBrush(System.Windows.Media.Color.FromRgb(255, 224, 102));
            btn.MouseLeave += (s, e) => btn.Background = new SolidColorBrush(System.Windows.Media.Color.FromRgb(245, 209, 66));
            btn.Click += (s, e) =>
            {
                NativeMethods.keybd_event(0xB3, 0, 0, UIntPtr.Zero);
                NativeMethods.keybd_event(0xB3, 0, NativeMethods.KEYEVENTF_KEYUP, UIntPtr.Zero);
            };
            return btn;
        }

        private Button MakeQuickChip(string glyph, string label, Action onClick)
        {
            var stack = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            stack.Children.Add(new TextBlock
            {
                Text = glyph,
                FontFamily = new System.Windows.Media.FontFamily("Segoe MDL2 Assets"),
                FontSize = 12,
                Foreground = new SolidColorBrush(System.Windows.Media.Color.FromRgb(245, 209, 66)),
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 6, 0)
            });
            stack.Children.Add(new TextBlock
            {
                Text = label,
                Foreground = System.Windows.Media.Brushes.White,
                FontSize = 11.5,
                VerticalAlignment = VerticalAlignment.Center
            });

            var btn = new Button
            {
                Content = stack,
                Background = System.Windows.Media.Brushes.Transparent,
                BorderThickness = new Thickness(0),
                Padding = new Thickness(10, 5, 10, 5),
                Margin = new Thickness(2, 0, 2, 0),
                Cursor = Cursors.Hand
            };
            var tpl = new ControlTemplate(typeof(Button));
            var b = new FrameworkElementFactory(typeof(Border));
            b.SetValue(Border.CornerRadiusProperty, new CornerRadius(8));
            b.SetBinding(Border.BackgroundProperty, new System.Windows.Data.Binding("Background") { RelativeSource = new System.Windows.Data.RelativeSource(System.Windows.Data.RelativeSourceMode.TemplatedParent) });
            b.SetBinding(Border.PaddingProperty, new System.Windows.Data.Binding("Padding") { RelativeSource = new System.Windows.Data.RelativeSource(System.Windows.Data.RelativeSourceMode.TemplatedParent) });
            var cp = new FrameworkElementFactory(typeof(ContentPresenter));
            cp.SetValue(ContentPresenter.HorizontalAlignmentProperty, HorizontalAlignment.Center);
            cp.SetValue(ContentPresenter.VerticalAlignmentProperty, VerticalAlignment.Center);
            b.AppendChild(cp);
            tpl.VisualTree = b;
            btn.Template = tpl;
            btn.MouseEnter += (s, e) => btn.Background = new SolidColorBrush(System.Windows.Media.Color.FromArgb(50, 245, 209, 66));
            btn.MouseLeave += (s, e) => btn.Background = System.Windows.Media.Brushes.Transparent;
            btn.Click += (s, e) => onClick();
            return btn;
        }

        private Button MakeMediaBtn(string glyph, string tip, byte vk, bool accent = false)
        {
            var btn = new Button
            {
                Content = glyph,
                ToolTip = tip,
                FontFamily = new System.Windows.Media.FontFamily("Segoe MDL2 Assets"),
                FontSize = accent ? 13 : 11,
                Foreground = accent
                    ? new SolidColorBrush(System.Windows.Media.Color.FromRgb(245, 209, 66))
                    : System.Windows.Media.Brushes.White,
                Background = System.Windows.Media.Brushes.Transparent,
                BorderThickness = new Thickness(0),
                Width = 26,
                Height = 26,
                Margin = new Thickness(1, 0, 1, 0),
                Cursor = Cursors.Hand
            };
            var tpl = new ControlTemplate(typeof(Button));
            var b = new FrameworkElementFactory(typeof(Border));
            b.SetValue(Border.CornerRadiusProperty, new CornerRadius(13));
            b.SetBinding(Border.BackgroundProperty, new System.Windows.Data.Binding("Background") { RelativeSource = new System.Windows.Data.RelativeSource(System.Windows.Data.RelativeSourceMode.TemplatedParent) });
            var cp = new FrameworkElementFactory(typeof(ContentPresenter));
            cp.SetValue(ContentPresenter.HorizontalAlignmentProperty, HorizontalAlignment.Center);
            cp.SetValue(ContentPresenter.VerticalAlignmentProperty, VerticalAlignment.Center);
            b.AppendChild(cp);
            tpl.VisualTree = b;
            btn.Template = tpl;
            btn.MouseEnter += (s, e) => btn.Background = new SolidColorBrush(System.Windows.Media.Color.FromArgb(55, 245, 209, 66));
            btn.MouseLeave += (s, e) => btn.Background = System.Windows.Media.Brushes.Transparent;
            btn.Click += (s, e) =>
            {
                NativeMethods.keybd_event(vk, 0, 0, UIntPtr.Zero);
                NativeMethods.keybd_event(vk, 0, NativeMethods.KEYEVENTF_KEYUP, UIntPtr.Zero);
            };
            return btn;
        }

        public void UpdateTrackTitle(string rawTitle, string sourceApp)
        {
            if (string.IsNullOrWhiteSpace(rawTitle)) rawTitle = "Reproduciendo audio";
            if (_titleText.Text != rawTitle) _titleText.Text = rawTitle;

            bool isSpotify = string.Equals(sourceApp, "Spotify", StringComparison.OrdinalIgnoreCase);
            bool isBrowser = !string.IsNullOrEmpty(sourceApp) && !isSpotify;
            string artist = isBrowser ? sourceApp : "Audio del sistema";
            string song = rawTitle;
            if (isSpotify && rawTitle.Contains(" - "))
            {
                int idx = rawTitle.IndexOf(" - ");
                artist = rawTitle.Substring(0, idx).Trim();
                song = rawTitle.Substring(idx + 3).Trim();
            }
            if (_expTitleText != null) _expTitleText.Text = song;
            if (_expArtistText != null) _expArtistText.Text = artist;
            if (_expSourceText != null) _expSourceText.Text = string.IsNullOrEmpty(sourceApp) ? "Audio" : sourceApp;
            if (_expArtBorder != null && _lastCoverKey != rawTitle)
            {
                _lastCoverKey = rawTitle;
                if (!(_expArtBorder.Background is ImageBrush))
                {
                    if (isSpotify)
                        _expArtBorder.Background = new SolidColorBrush(System.Windows.Media.Color.FromRgb(29, 185, 84));
                    else if (string.Equals(sourceApp, "Edge", StringComparison.OrdinalIgnoreCase))
                        _expArtBorder.Background = new SolidColorBrush(System.Windows.Media.Color.FromRgb(0, 120, 212));
                    else if (string.Equals(sourceApp, "Brave", StringComparison.OrdinalIgnoreCase))
                        _expArtBorder.Background = new SolidColorBrush(System.Windows.Media.Color.FromRgb(251, 84, 43));
                    else if (string.Equals(sourceApp, "Chrome", StringComparison.OrdinalIgnoreCase))
                        _expArtBorder.Background = new SolidColorBrush(System.Windows.Media.Color.FromRgb(66, 133, 244));
                    else
                        _expArtBorder.Background = new SolidColorBrush(System.Windows.Media.Color.FromRgb(64, 72, 94));
                    if (_expArtGlyph != null) _expArtGlyph.Visibility = Visibility.Visible;
                }

                FetchAlbumCoverAsync(rawTitle);
            }
        }

        private void FetchAlbumCoverAsync(string trackKey)
        {
            if (string.IsNullOrEmpty(_coverScript) || !File.Exists(_coverScript)) return;
            ThreadPool.QueueUserWorkItem(_ =>
            {
                try
                {
                    var psi = new ProcessStartInfo
                    {
                        FileName = "powershell.exe",
                        Arguments = "-NoProfile -WindowStyle Hidden -ExecutionPolicy Bypass -File \"" + _coverScript + "\" -OutPath \"" + _coverPath + "\"",
                        CreateNoWindow = true,
                        UseShellExecute = false,
                        WindowStyle = ProcessWindowStyle.Hidden
                    };
                    using (var p = Process.Start(psi))
                    {
                        if (p != null) p.WaitForExit(5000);
                    }
                    if (!File.Exists(_coverPath)) return;

                    byte[] bytes = File.ReadAllBytes(_coverPath);
                    if (bytes.Length == 0) return;

                    Dispatcher.BeginInvoke(new Action(() =>
                    {
                        if (_lastCoverKey != trackKey) return;
                        try
                        {
                            using (var ms = new MemoryStream(bytes))
                            {
                                var bmp = new BitmapImage();
                                bmp.BeginInit();
                                bmp.StreamSource = ms;
                                bmp.CacheOption = BitmapCacheOption.OnLoad;
                                bmp.DecodePixelWidth = 152;
                                bmp.EndInit();
                                bmp.Freeze();
                                _expArtBorder.Background = new ImageBrush(bmp) { Stretch = Stretch.UniformToFill };
                                if (_expArtGlyph != null) _expArtGlyph.Visibility = Visibility.Collapsed;
                            }
                        }
                        catch { }
                    }));
                }
                catch { }
            });
        }

        public void ShowCapsule()
        {
            if (_isShowing && Visibility == Visibility.Visible) return;
            _isShowing = true;
            Opacity = 0;
            _capsuleSlide.Y = -10;
            Show();
            BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(200)));
            _capsuleSlide.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(-10, 0, TimeSpan.FromMilliseconds(220))
            {
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
            });
        }

        public void HideCapsule()
        {
            if (!_isShowing && Visibility != Visibility.Visible) return;
            _isShowing = false;
            var fade = new DoubleAnimation(1, 0, TimeSpan.FromMilliseconds(160));
            _capsuleSlide.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(0, -8, TimeSpan.FromMilliseconds(160)));
            fade.Completed += (s, e) => { if (!_isShowing) Hide(); };
            BeginAnimation(OpacityProperty, fade);
        }
    }

    public static class AudioStandbyWatcher
    {
        private static DispatcherTimer _timer;
        private static DispatcherTimer _osdTimer;
        private static DateTime _lastSoundTime = DateTime.MinValue;
        private static FloatingMusicCapsule _capsule;

        public static void Start()
        {
            try
            {
                _capsule = new FloatingMusicCapsule();
                _timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(250) };
                _timer.Tick += OnTick;
                _timer.Start();

                // Fast lightweight loop (40 ms) so the native Win10 volume/media box never flashes
                _osdTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(40) };
                _osdTimer.Tick += (s, e) => NativeMethods.HideWin10VolumeOSD();
                _osdTimer.Start();
            }
            catch { }
        }

        private static Tuple<string, string> GetActiveMediaInfo()
        {
            try
            {
                foreach (var p in Process.GetProcessesByName("Spotify"))
                {
                    string t = p.MainWindowTitle;
                    if (!string.IsNullOrWhiteSpace(t) &&
                        !t.Equals("Spotify", StringComparison.OrdinalIgnoreCase) &&
                        !t.Equals("Spotify Free", StringComparison.OrdinalIgnoreCase) &&
                        !t.Equals("Spotify Premium", StringComparison.OrdinalIgnoreCase))
                    {
                        return Tuple.Create(t, "Spotify");
                    }
                }

                var browsers = new[]
                {
                    Tuple.Create("msedge", "Edge"),
                    Tuple.Create("brave", "Brave"),
                    Tuple.Create("chrome", "Chrome"),
                    Tuple.Create("firefox", "Firefox"),
                    Tuple.Create("opera", "Opera")
                };
                foreach (var b in browsers)
                {
                    foreach (var p in Process.GetProcessesByName(b.Item1))
                    {
                        string t = p.MainWindowTitle;
                        if (string.IsNullOrWhiteSpace(t)) continue;
                        string clean = t.Replace("\u200b", "").Trim();
                        string[] suffixes = {
                            " - Personal - Microsoft Edge",
                            " - Work - Microsoft Edge",
                            " - Microsoft Edge",
                            " - Brave",
                            " - Google Chrome",
                            " — Mozilla Firefox",
                            " - Mozilla Firefox",
                            " - Opera"
                        };
                        foreach (var sfx in suffixes)
                        {
                            if (clean.EndsWith(sfx, StringComparison.OrdinalIgnoreCase))
                                clean = clean.Substring(0, clean.Length - sfx.Length).Trim();
                        }
                        if (clean.EndsWith(" - YouTube", StringComparison.OrdinalIgnoreCase))
                            clean = clean.Substring(0, clean.Length - " - YouTube".Length).Trim();

                        if (!string.IsNullOrWhiteSpace(clean) &&
                            !clean.Equals("New Tab", StringComparison.OrdinalIgnoreCase) &&
                            !clean.Equals("Nueva pestaña", StringComparison.OrdinalIgnoreCase))
                        {
                            return Tuple.Create(clean, b.Item2);
                        }
                    }
                }
            }
            catch { }
            return Tuple.Create("Reproduciendo audio", "");
        }

        private static float GetCurrentPeak()
        {
            try
            {
                var enumerator = (IMMDeviceEnumerator)(new MMDeviceEnumeratorComObject());
                IMMDevice device;
                if (enumerator.GetDefaultAudioEndpoint(0, 1, out device) == 0 && device != null)
                {
                    Guid iid = new Guid("C02216F6-8C67-4B5B-9D00-D008E73E0064");
                    object obj;
                    if (device.Activate(ref iid, 23, IntPtr.Zero, out obj) == 0 && obj != null)
                    {
                        var meter = (IAudioMeterInformation)obj;
                        float peak;
                        if (meter.GetPeakValue(out peak) == 0) return peak;
                    }
                }
            }
            catch { }
            return 0f;
        }

        private static void OnTick(object sender, EventArgs e)
        {
            // Keep the old Windows 10 top-left volume/media square hidden
            NativeMethods.HideWin10VolumeOSD();

            if (_capsule == null) return;
            float peak = GetCurrentPeak();
            if (peak > 0.0015f)
            {
                var info = GetActiveMediaInfo();
                if (string.Equals(info.Item2, "Spotify", StringComparison.OrdinalIgnoreCase))
                {
                    _lastSoundTime = DateTime.Now;
                    _capsule.UpdateTrackTitle(info.Item1, info.Item2);
                    _capsule.ShowCapsule();
                    _capsule.UpdateEqualizer(peak);
                }
                else
                {
                    _capsule.UpdateEqualizer(0f);
                    if ((DateTime.Now - _lastSoundTime).TotalSeconds >= 1.2)
                    {
                        _capsule.HideCapsule();
                    }
                }
            }
            else
            {
                _capsule.UpdateEqualizer(0f);
                if ((DateTime.Now - _lastSoundTime).TotalSeconds >= 1.2)
                {
                    _capsule.HideCapsule();
                }
            }
        }
    }

    public static class TaskbarXWatchdog
    {
        private static DispatcherTimer _timer;
        private static IntPtr _lastTrayHwnd = IntPtr.Zero;
        private static string _taskbarXPath;
        private const string Args = "-tbs=1 -hps=1 -hss=1 -as=cubiceaseinout -asp=300 -lr=250 -dtbsowm=0";

        public static void Start()
        {
            try
            {
                string appDir = Path.GetDirectoryName(System.Reflection.Assembly.GetExecutingAssembly().Location);
                string parentDir = Path.GetDirectoryName(appDir);

                // Supports both portable layout (..\TaskbarX\TaskbarX.exe) and workspace layout (..\2-Barra_Tareas_Win11\TaskbarX\TaskbarX.exe)
                string p1 = Path.Combine(parentDir, "TaskbarX", "TaskbarX.exe");
                string p2 = Path.Combine(parentDir, "2-Barra_Tareas_Win11", "TaskbarX", "TaskbarX.exe");
                _taskbarXPath = File.Exists(p1) ? p1 : (File.Exists(p2) ? p2 : null);
                if (string.IsNullOrEmpty(_taskbarXPath)) return;

                _lastTrayHwnd = NativeMethods.FindWindow("Shell_TrayWnd", null);
                _timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(3) };
                _timer.Tick += OnTick;
                _timer.Start();
            }
            catch { }
        }

        private static void OnTick(object sender, EventArgs e)
        {
            try
            {
                IntPtr trayHwnd = NativeMethods.FindWindow("Shell_TrayWnd", null);
                if (trayHwnd == IntPtr.Zero) return;

                bool running = Process.GetProcessesByName("TaskbarX").Length > 0;
                bool explorerRestarted = (_lastTrayHwnd != IntPtr.Zero && trayHwnd != _lastTrayHwnd);

                if (!running || explorerRestarted)
                {
                    _lastTrayHwnd = trayHwnd;
                    if (explorerRestarted)
                    {
                        foreach (var p in Process.GetProcessesByName("TaskbarX"))
                        {
                            try { p.Kill(); } catch { }
                        }
                    }
                    Process.Start(new ProcessStartInfo
                    {
                        FileName = _taskbarXPath,
                        Arguments = Args,
                        UseShellExecute = false,
                        CreateNoWindow = true,
                        WindowStyle = ProcessWindowStyle.Hidden
                    });
                }
                else
                {
                    _lastTrayHwnd = trayHwnd;
                }
            }
            catch { }
        }
    }

    public class Program
    {
        private static IntPtr _hookId = IntPtr.Zero;
        private static NativeMethods.LowLevelKeyboardProc _proc = HookCallback;
        private static bool _winDown = false;
        private static bool _chordUsed = false;
        private static StartMenuWindow _window;

        [STAThread]
        public static void Main()
        {
            bool createdNew;
            using (Mutex mutex = new Mutex(true, "Local\\RayquazaStartMenu_SingleInstance", out createdNew))
            {
                if (!createdNew) return;

                var app = new Application();
                app.ShutdownMode = ShutdownMode.OnExplicitShutdown;
                _window = new StartMenuWindow();
                TaskbarXWatchdog.Start();
                // Floating Spotify capsule disabled per user preference (only Start Menu + TaskbarX run)
                // AudioStandbyWatcher.Start();

                using (Process curProcess = Process.GetCurrentProcess())
                using (ProcessModule curModule = curProcess.MainModule)
                {
                    _hookId = NativeMethods.SetWindowsHookEx(NativeMethods.WH_KEYBOARD_LL, _proc, NativeMethods.GetModuleHandle(curModule.ModuleName), 0);
                }

                app.Run();
                NativeMethods.UnhookWindowsHookEx(_hookId);
            }
        }

        private static IntPtr HookCallback(int nCode, IntPtr wParam, IntPtr lParam)
        {
            if (nCode >= 0)
            {
                var kb = (NativeMethods.KBDLLHOOKSTRUCT)Marshal.PtrToStructure(lParam, typeof(NativeMethods.KBDLLHOOKSTRUCT));
                bool injected = (kb.flags & NativeMethods.LLKHF_INJECTED) != 0;

                if (!injected)
                {
                    int msg = wParam.ToInt32();
                    bool isDown = (msg == NativeMethods.WM_KEYDOWN || msg == NativeMethods.WM_SYSKEYDOWN);
                    bool isUp = (msg == NativeMethods.WM_KEYUP || msg == NativeMethods.WM_SYSKEYUP);
                    bool isWin = (kb.vkCode == NativeMethods.VK_LWIN || kb.vkCode == NativeMethods.VK_RWIN);
                    byte winVk = (byte)kb.vkCode;

                    if (isWin && isDown)
                    {
                        if (!_winDown)
                        {
                            _winDown = true;
                            _chordUsed = false;
                        }
                    }
                    else if (isWin && isUp)
                    {
                        bool wasCleanTap = _winDown && !_chordUsed;
                        _winDown = false;
                        _chordUsed = false;

                        if (wasCleanTap)
                        {
                            // Synchronous mask (no ThreadPool race condition!) so Windows 10 never opens Start/Search
                            NativeMethods.keybd_event(NativeMethods.VK_LCONTROL, 0, 0, UIntPtr.Zero);
                            NativeMethods.keybd_event(winVk, 0, NativeMethods.KEYEVENTF_KEYUP, UIntPtr.Zero);
                            NativeMethods.keybd_event(NativeMethods.VK_LCONTROL, 0, NativeMethods.KEYEVENTF_KEYUP, UIntPtr.Zero);

                            _window.Dispatcher.BeginInvoke(new Action(() => _window.ToggleMenu()));
                            return (IntPtr)1;
                        }
                    }
                    else if (_winDown && isDown)
                    {
                        _chordUsed = true;
                    }
                }
            }
            return NativeMethods.CallNextHookEx(_hookId, nCode, wParam, lParam);
        }
    }
}
