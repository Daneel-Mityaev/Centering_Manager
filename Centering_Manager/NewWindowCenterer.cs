using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Web;
using System.Windows.Forms;
using static Centering_Manager.Program;
using static Centering_Manager.WindowApi;

namespace Centering_Manager
{
    /// <summary>
    /// Отслеживает появление новых окон и центрирует их на экране.
    /// </summary>
    internal class NewWindowCenterer
    {
        /// <summary>Признак первичного прохода: на нём окна только запоминаются, без центрирования.</summary>
        private bool isPrimaryRecord = false;

        /// <summary>Ширина экрана в пикселях.</summary>
        private int screenWidth = GetSystemMetrics(SM_CXSCREEN);

        /// <summary>Высота экрана в пикселях.</summary>
        private int screenHeight = GetSystemMetrics(SM_CYSCREEN);

        /// <summary>Окна, уже обработанные перебором через <see cref="EnumWindows"/>.</summary>
        private HashSet<IntPtr> openedWindow = new HashSet<IntPtr>();

        /// <summary>Обнаруженные окна с заголовками — для отображения и дальнейшей логики.</summary>
        private readonly List<WindowListItem> detectedWindows = new List<WindowListItem>();

        /// <summary>Таймер, по тику которого выполняется перебор окон.</summary>
        private System.Windows.Forms.Timer timerCentering = new System.Windows.Forms.Timer();

        /// <summary>Процессы, которые пользователь добавил в игнор вручную.</summary>
        private readonly HashSet<string> ignoredUserProcesses = new HashSet<string>();

        /// <summary>Имена классов окон, которые не нужно центрировать (системные/служебные).</summary>
        private HashSet<string> ignoredClasses = new HashSet<string>
        {
            "Shell_TrayWnd", // панель задач 
            "NotifyIconOverflowWindow", // трей
            "ToolbarWindow32",
            "DV2ControlHost",
            "MsgrIMEWindowClass",
            "SysShadow",

            "Button",
            "ComboBox",
            "ComboLBox",
            "Edit",
            "ListBox",
            "ScrollBar",
            "Static",

            "SysListView32",
            "SysTreeView32",
            "Tooltips_class32",
            "WorkerW",
            "Progman",
            "EdgeUiInputWndClass",
            "ApplicationManager_DesktopShellWindow",
            "Windows.UI.Core.CoreWindow",
            "Xaml_WindowedPopupClass",
            "Popup",
            "TaskListOverlayWnd",
            "MSTaskSwWClass",
            "TaskListView",
            "TaskListThumbnailWnd",

            "#32768",
            "#32769",
            "#32770",
            "#32771",
            "#32772",
            "DDEMLEvent",
            "Сообщение",
            "Message",
            "MDIClient",
            "tooltips_class32",
            "#32774",
            "msctls_progress32",
            "msctls_trackbar32",
            "msctls_updown32",
            "msctls_statusbar32",
            "SysHeader32",
            "SysTabControl32",
            "ReBarWindow32",
            "ComboBoxEx32",
            "SysLink",
            "SysIPAddress32",
            "SysMonthCal32",
            "SysDateTimePick32",
            "SysAnimate32",
            "SysPager",
            "NativeFontCtl",
            "RichEdit",
            "RichEdit20A",
            "RichEdit20W",
            "RichEdit50W",
            "MS_WINNOTE",
            "VBBubble",
            "SuperGrid",
            "MultitaskingViewFrame", // альтаб
            "Internet Explorer_Hidden",
            "Winit Thread Event Target",

            "Shell_SecondaryTrayWnd",
            "Windows.UI.Input.InputSite.WindowClass",
            "Windows.UI.Composition.DesktopWindowContentBridge",
            "TopLevelWindowForOverflowXamlIsland",
            "XamlExplorerHostIslandWindow",
            "ForegroundStaging",
            "IME",
            "MSCTFIME UI",
            "Chrome_WidgetWin_0",
            "CEF-OSC-WIDGET",
            "Qt5QWindowToolSaveBits",
            "Qt6QWindowToolSaveBits",
            "SysDragImage",
            "Ghost",

            "neilswitcher2", // временно, потом в пользовательские исключения перенести
        };

        /// <summary>Имена процессов, которые не нужно центрировать (системные процессы Windows).</summary>
        private HashSet<string> ignoredProcesses = new HashSet<string>
        {
            "StartMenuExperienceHost",
            "ShellExperienceHost",
            "SearchUI",
            "ApplicationFrameHost",
            "SystemSettings",
            "TextInputHost",
            "LockApp",
            "GameBar",
            "explorer",
        };

        /// <summary>Делегат-обработчик перехватчика (хука) появления новых окон.</summary>
        private Wineventproc _wineventproc = null;

        /// <summary>Делегат-обработчик перехватчика (хука) уничтожения окон.</summary>
        private Wineventproc _wineventprocDelete = null;

        /// <summary>Дескриптор перехватчика (хука) <c>EVENT_OBJECT_SHOW</c>. <see cref="IntPtr.Zero"/>, если перехватчик (хук) не установлен.</summary>
        private IntPtr hook = IntPtr.Zero;

        /// <summary>Дескриптор перехватчика (хука) <c>EVENT_OBJECT_DESTROY</c>. <see cref="IntPtr.Zero"/>, если перехватчик (хук) не установлен.</summary>
        private IntPtr hookDelete = IntPtr.Zero;


        /// <summary>
        /// Инициализирует таймер центрирования и подписывается на его тик.
        /// <br/>
        /// Устанавливает перехватчик (хук) <c>EVENT_OBJECT_DESTROY</c> для удаления мёртвых HWND из коллекций.
        /// </summary>
        public NewWindowCenterer()
        {
            _wineventprocDelete = new Wineventproc(ProcessWindowEvent);
            hookDelete = SetWinEventHook(EVENT_OBJECT_DESTROY, EVENT_OBJECT_DESTROY, IntPtr.Zero, _wineventprocDelete, 0, 0, WINEVENT_OUTOFCONTEXT | WINEVENT_SKIPOWNPROCESS);

            if (hookDelete == IntPtr.Zero)
            {
                Debug.WriteLine("Не удалось установить хук EVENT_OBJECT_DESTROY.");
                _wineventprocDelete = null;
            }

            timerCentering.Interval = 10;
            timerCentering.Tick += OnTimerTick;
        }

        /// <summary>
        /// Включает или выключает циклическое центрирование через опрос (управляет таймером).
        /// <br/>
        /// При <see langword="true"/>, если таймер был выключен, вызовет <see cref="CollectOpenWindows"/> для перечесления первичных окон и включет таймер.
        /// <br/>
        /// При <see langword="false"/>, останавливает таймер (останавливает центрирование).
        /// </summary>
        /// <value>
        /// <see langword="true"/> - таймер включён и идёт центрирование. <br/>
        /// <see langword="false"/> - таймер выключен, центрирование остановлено. <br/>
        /// </value>
        internal bool IsCenteringEnabledPolling
        {
            get
            {
                return timerCentering.Enabled;
            }
            set
            {
                if (value)
                {
                    if (!timerCentering.Enabled)
                    {
                        CollectOpenWindows();
                        timerCentering.Start();
                    }
                }
                else
                {
                    timerCentering.Stop();
                }
            }
        }

        /// <summary>
        /// Включает или выключает отслеживание и центрирование новых окон через системный перехватчик (хук) событий Windows.
        /// <br/>
        /// При <see langword="true"/>, если перехватчик (хук) был не установлен, вызовет <see cref="CollectOpenWindows"/> для перечесления первичных окон, а затем установит перехватчик (хук).
        /// <br/>
        /// При <see langword = "false" /> снимает активный перехватчик (хук) через<see cref = "HookRemoving" />.
        /// </summary>
        /// <value>
        /// <see langword="true"/> - перехватчик (хук) установлен, идёт отслеживание и центрирование окон.. <br/>
        /// <see langword="false"/> - перехватчик (хук) не установлен, центрирование остановлено. <br/>
        /// </value>
        internal bool IsCenteringEnabledHook
        {
            get
            {
                if(hook == IntPtr.Zero)
                {
                    return false;
                }
                return true;
            }
            set
            {
                if(value)
                {
                    if (_wineventproc == null && hook == IntPtr.Zero)
                    {
                        CollectOpenWindows();

                        _wineventproc = new Wineventproc(ProcessWindowEvent);

                        hook = SetWinEventHook(EVENT_OBJECT_SHOW, EVENT_OBJECT_SHOW, IntPtr.Zero, _wineventproc, 0, 0, WINEVENT_OUTOFCONTEXT | WINEVENT_SKIPOWNPROCESS);

                        if (hook == IntPtr.Zero)
                        {
                            Debug.WriteLine("Не удалось установить хук.");
                            _wineventproc = null;
                            return;
                        }
                        Debug.WriteLine("Хук установлен.");
                    }
                }
                else
                {
                    if (_wineventproc != null && hook != IntPtr.Zero)
                    {
                        HookRemoving();
                    }
                }  
            }
        }

        /// <summary>
        /// Список всех обнаруженных окон, подходящих для центрирования.
        /// </summary>
        /// <returns>
        /// Коллекция только для чтения, содержащая элементы <see cref="WindowListItem"/>.
        /// Каждый элемент позволяет получить:
        /// <list type="bullet">
        ///   <item><description><see cref="WindowListItem.HWND"/> — дескриптор окна (<see cref="IntPtr"/>).</description></item>
        ///   <item><description><see cref="WindowListItem.Title"/> — заголовок окна (<see cref="string"/>).</description></item>
        /// </list>
        /// </returns>
        internal IReadOnlyList<WindowListItem> DetectedWindows
        {
            get
            {
                return detectedWindows;
            }
        }

        /// <summary>
        /// Список всех пользовательских исключений (только для чтения).
        /// </summary>
        internal IReadOnlyCollection<string> IgnoredUserProcesses
        {
            get
            {
                return ignoredUserProcesses;
            }
        }

        /// <summary>Событие: обнаружено новое окно.</summary>
        internal event Action<WindowListItem> NewWindowDetected;

        /// <summary>Событие: обнаружено закрытие окна.</summary>
        internal event Action<WindowListItem> DeleteWindowDetected;

        /// <summary>
        /// Вызывается при закрытии формы.
        /// <br/>
        /// Останавливает таймер, отписывается от перехватчика (хука) отслеживания удаления hWnd, очищает списки отслеживаемых окон.
        /// </summary>
        internal void OnClosing()
        {
            IsCenteringEnabledPolling = false;
            timerCentering.Tick -= OnTimerTick;
            timerCentering.Dispose();

            HookRemoving();

            if (hookDelete != IntPtr.Zero)
            {
                UnhookWinEvent(hookDelete);
                hookDelete = IntPtr.Zero;
            }
            _wineventprocDelete = null;

            openedWindow.Clear();
            detectedWindows.Clear();
            ignoredUserProcesses.Clear();
        }

        /// <summary>
        /// Добавляет процесс указанного окна в список исключений и удаляет все открытые окна этого процесса из отслеживаемых коллекций.
        /// </summary>
        /// <param name="hWnd">Дескриптор окна HWND, процесс которого необходимо добавить в исключения.</param>
        /// <returns>Имя процесса, добавленного в список исключений.</returns>
        internal string AddToIgnoredUserProcesses(IntPtr hWnd)
        {
            string title = GetProcessesTitleHWND(hWnd);

            AddToIgnoredUserProcesses(title);

            return title;
        }

        /// <summary>
        /// Добавляет процесс с указанным именем в список исключений и удаляет все его открытые окна из отслеживаемых коллекций.
        /// </summary>
        /// <param name="title">Имя процесса (без расширения <c>.exe</c>), который необходимо добавить в исключения.</param>
        internal void AddToIgnoredUserProcesses(string title)
        {
            if(title == null || title == "")
            {
                return;
            }

            if(ignoredUserProcesses.Contains(title))
            {
                return;
            }
            ignoredUserProcesses.Add(title);

            List<WindowListItem> itemsToRemove = new List<WindowListItem>();

            foreach (WindowListItem x in detectedWindows)
            {
                if (GetProcessesTitleHWND(x.HWND) == title)
                {
                    itemsToRemove.Add(x);
                }
            }

            foreach (WindowListItem item in itemsToRemove)
            {
                openedWindow.Remove(item.HWND);
                detectedWindows.Remove(item);
                DeleteWindowDetected?.Invoke(item);

                Debug.WriteLine($"(Ушло в исключение) Окно удалено из списков: HWND: {item.HWND}");
            }

            Debug.WriteLine($"Процесс добавлен в исключение: {title}");
        }

        /// <summary>
        /// Удаляет процесс с указанным именем из списка исключений.
        /// <br/>
        /// Если отслеживание активно (<see cref="IsCenteringEnabledPolling"/> или <see cref="IsCenteringEnabledHook"/>), <br/>
        /// то запускает повторный поиск окон через <see cref="CollectOpenWindows"/> для возврата окон этого процесса в отслеживание.
        /// </summary>
        /// <param name="title">Имя процесса (без расширения <c>.exe</c>), который необходимо убрать из исключений.</param>
        internal void RemoveToIgnoredUserProcesses(string title)
        {
            ignoredUserProcesses.Remove(title);

            Debug.WriteLine($"Процесс удален из исключения: {title}");

            if(IsCenteringEnabledPolling || IsCenteringEnabledHook)
            {
                CollectOpenWindows();
            }
        }

        /// <summary>
        /// Собирает текстовую сводку с технической информацией об указанном окне (HWND, заголовок, PID, имя процесса и класс).
        /// </summary>
        /// <param name="hWnd">Дескриптор проверяемого окна.</param>
        /// <param name="title">Заголовок окна. Если не указан null, заголовок будет получен автоматически.</param>
        /// <returns>Форматированная строка со сведениями об окне или сообщение об ошибке.</returns>
        internal string GetWindowInformation(IntPtr hWnd, string title = null)
        {
            try
            {
                if (title == null)
                {
                    title = GetWindowTitle(hWnd);
                }

                string hWndSting = hWnd.ToString();
                uint processId = 0;
                GetWindowThreadProcessId(hWnd, out processId);
                string processIdString = processId.ToString();
                string processesTitle = GetProcessesTitleHWND(hWnd);
                string windowsClass = GetWindowClass(hWnd);

                string infoText = "";
                infoText += "Заголовок:\t\t" + title + "\n\n";
                infoText += "HWND:\t\t\t" + hWndSting + "\n";
                infoText += "ID процесса:\t\t" + processIdString + "\n";
                infoText += "Имя процесса:\t\t" + processesTitle + "\n";
                infoText += "Класс:\t\t\t" + windowsClass + "\n";

                return infoText;
            }
            catch
            {
                return "Неудалось получить информацию об этом окне.";
            }
        }

        /// <summary>
        /// Принудительно перемещает окно в центр экрана, предварительно восстанавливая его из свернутого состояния.
        /// </summary>
        /// <param name="hWnd">Дескриптор целевого окна.</param>
        internal void RecenterWindow(IntPtr hWnd)
        {
            if(IsZoomed(hWnd))
            {
                return;
            }
            if (IsIconic(hWnd))
            {
                ShowWindow(hWnd, SW_RESTORE);
                if ((GetWindowPlacementFlag(hWnd) & WPF_RESTORETOMAXIMIZED) != 0)
                {
                    return;
                }
            }
            CenterWindow(hWnd);
        }

        /// <summary>Центрирует окно на экране, сохраняя его размер.</summary>
        /// <param name="hWnd">Дескриптор окна.</param>
        private void CenterWindow(IntPtr hWnd)
        {
            RECT rect;
            if (!GetWindowRect(hWnd, out rect))
            {
                return;
            }

            int windowWidth = rect.Right - rect.Left;
            int windowHeight = rect.Bottom - rect.Top;

            int screenXCenter = (screenWidth - windowWidth) / 2;
            int screenYCenter = (screenHeight - windowHeight) / 2;

            Debug.WriteLine($"old: {rect.Right}, {rect.Left}, {rect.Bottom}, {rect.Top}");
            SetWindowPos(hWnd, IntPtr.Zero, screenXCenter, screenYCenter, 0, 0, SWP_NOSIZE | SWP_NOZORDER | SWP_NOACTIVATE);

            if (!GetWindowRect(hWnd, out rect))
            {
                return;
            }
            Debug.WriteLine($"new: {rect.Right}, {rect.Left}, {rect.Bottom}, {rect.Top}");
        }

        /// <summary>
        /// Обработчик WinEventHook (EVENT_OBJECT_SHOW): проверяет окно и центрирует его.
        /// <br/>
        /// Обработчик WinEventHook (EVENT_OBJECT_DESTROY): удаляет старые окна из коллекций.
        /// </summary>
        /// <param name="hWinEventHook">Дескриптор перехватчика (хука).</param>
        /// <param name="eventType">Тип события.</param>
        /// <param name="hWnd">Дескриптор окна.</param>
        /// <param name="idObject">Идентификатор объекта (0 — само окно).</param>
        /// <param name="idChild">Идентификатор дочернего объекта.</param>
        /// <param name="dwEventThread">Поток, сгенерировавший событие.</param>
        /// <param name="dwmsEventTime">Время события в мс.</param>
        private void ProcessWindowEvent(IntPtr hWinEventHook, uint eventType, IntPtr hWnd, int idObject, int idChild, uint dwEventThread, uint dwmsEventTime)
        {
            if (eventType == EVENT_OBJECT_DESTROY)
            {
                RemoveWindow(hWnd);
                return;
            }

            if (idObject != 0)
            {
                return;
            }

            if (eventType == EVENT_OBJECT_SHOW)
            {
                if (openedWindow.Contains(hWnd))
                {
                    //Debug.WriteLine($"Пропущено: Title: {GetWindowTitle(hWnd)}, HWND: {hWnd}, Class: {GetWindowClass(hWnd)}, Visible: {IsWindowVisible(hWnd)}, IsZoomed: {IsZoomed(hWnd)}, IsIconic: {IsIconic(hWnd)}");
                    return;
                }

                if (IsCorrectWindow(hWnd))
                {
                    string title = GetWindowTitle(hWnd);
                    WindowListItem item = new WindowListItem(hWnd, title);

                    Debug.WriteLine($"Новое окно: Title: {title}, HWND: {hWnd}, Class: {GetWindowClass(hWnd)}, Visible: {IsWindowVisible(hWnd)}, IsZoomed: {IsZoomed(hWnd)}, IsIconic: {IsIconic(hWnd)}");
                    if (!isPrimaryRecord)
                    {
                        CenterWindow(hWnd);
                    }
                    openedWindow.Add(hWnd);
                    detectedWindows.Add(item);
                    NewWindowDetected?.Invoke(item);
                }
            }
        }

        /// <summary>
        /// Выполняет первичный проход по окнам (только запоминание).
        /// </summary>
        private void CollectOpenWindows()
        {
            isPrimaryRecord = true;
            EnumWindows(EnumWindow, IntPtr.Zero);
            isPrimaryRecord = false;
        }

        /// <summary>
        /// Снимает системный перехватчик (хук) событий Windows и освобождает ссылку на делегат <see cref="_wineventproc"/>.
        /// </summary>
        private void HookRemoving()
        {
            if (hook != IntPtr.Zero)
            {
                UnhookWinEvent(hook);
                hook = IntPtr.Zero;
            }
            _wineventproc = null;
            Debug.WriteLine("Хук удален.");
        }

        /// <summary>Возвращает заголовок окна или пустую строку, если заголовка нет.</summary>
        /// <param name="hWnd">Дескриптор окна.</param>
        private string GetWindowTitle(IntPtr hWnd)
        {
            int length = GetWindowTextLength(hWnd);
            if (length > 0)
            {
                StringBuilder heading = new StringBuilder(length + 1);
                GetWindowText(hWnd, heading, heading.Capacity);
                return heading.ToString();
            }
            return string.Empty;
        }

        /// <summary>
        /// Обработчик тика таймера: обрабатывает новые окна.
        /// </summary>
        private void OnTimerTick(object sender, EventArgs e)
        {
            EnumWindows(EnumWindow, IntPtr.Zero);
        }

        /// <summary>
        /// Функция обратного вызова для <see cref="EnumWindows"/>.<br/>
        /// Для каждого подходящего окна добавляет его в <see cref="openedWindow"/> и (кроме первичного прохода) центрирует.
        /// </summary>
        /// <param name="hWnd">Дескриптор окна.</param>
        /// <param name="lParam">Пользовательский параметр (не используется).</param>
        /// <returns><see langword="true"/>, чтобы продолжить перебор (перейти к следующему окну).</returns>
        private bool EnumWindow(IntPtr hWnd, IntPtr lParam)
        {
            if (openedWindow.Contains(hWnd))
            {
                //Debug.WriteLine($"Пропущено: Title: {GetWindowTitle(hWnd)}, HWND: {hWnd}, Class: {GetWindowClass(hWnd)}, Visible: {IsWindowVisible(hWnd)}, IsZoomed: {IsZoomed(hWnd)}, IsIconic: {IsIconic(hWnd)}");
                return true;
            }

            if (IsCorrectWindow(hWnd))
            {
                string title = GetWindowTitle(hWnd);
                WindowListItem item = new WindowListItem(hWnd, title);

                Debug.WriteLine($"Новое окно: Title: {title}, HWND: {hWnd}, Class: {GetWindowClass(hWnd)}, Visible: {IsWindowVisible(hWnd)}, IsZoomed: {IsZoomed(hWnd)}, IsIconic: {IsIconic(hWnd)}");
                if (!isPrimaryRecord)
                {
                    CenterWindow(hWnd);
                }
                openedWindow.Add(hWnd); //ProcessesTitleHWND(hWnd)
                detectedWindows.Add(item);
                NewWindowDetected?.Invoke(item);
            }

            return true;
        }

        /// <summary>
        /// Проверяет, подходит ли окно для центрирования: видимо, не развёрнуто/свёрнуто, не дочернее, класс и процесс не в игнор-списках.
        /// </summary>
        /// <param name="hWnd">Дескриптор окна.</param>
        /// <returns>
        /// <see langword="true"/>, если окно можно центрировать.<br/>
        /// <see langword="false"/>, если окно нельзя центрировать.
        /// </returns>
        private bool IsCorrectWindow(IntPtr hWnd)
        {
            if (hWnd == IntPtr.Zero)
            {
                return false;
            }
            if (!IsWindowVisible(hWnd))
            {
                return false;
            }

            int cloaked;
            if (DwmGetWindowAttribute(hWnd, DWMWA_CLOAKED, out cloaked, sizeof(int)) == S_OK && cloaked != 0)
            {
                return false;
            }

            if (IsZoomed(hWnd)) // || IsIconic(hWnd)
            {
                return false;
            }

            if (IsIconic(hWnd))
            {
                if ((GetWindowPlacementFlag(hWnd) & WPF_RESTORETOMAXIMIZED) != 0)
                {
                    return false;
                }
            }

            if (!IsWindow(hWnd))
            {
                return false;
            }
            if (GetWindow(hWnd, GW_OWNER) != IntPtr.Zero)
            {
                return false;
            }

            long exStyle = GetWindowLongPtr(hWnd, GWL_EXSTYLE).ToInt64();
            
            /*
            if ((exStyle & WS_EX_APPWINDOW) != 0)
            {
                return false;
            }*/

            if ((exStyle & WS_EX_TOOLWINDOW) != 0 || (exStyle & WS_EX_NOACTIVATE) != 0)
            {
                return false;
            }

            if (GetParent(hWnd) != IntPtr.Zero)
            {
                return false;
            }

            string className = GetWindowClass(hWnd);

            if (ignoredClasses.Contains(className))
            {
                return false;
            }

            uint processId = 0;
            GetWindowThreadProcessId(hWnd, out processId);
            if (processId == 0)
            {
                return false;
            }

            string processTitle = GetProcessesTitle(processId);

            if (ignoredUserProcesses.Contains(processTitle))
            {
                return false;
            }

            if (ignoredProcesses.Contains(processTitle))
            {
                if (processTitle == "explorer")
                {
                    if (className != "CabinetWClass" && className != "ExploreWClass")
                    {
                        return false;
                    }
                }
                else
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>Возвращает имя процесса по дескриптору окна (в нижнем регистре) или пустую строку.</summary>
        /// <param name="hWnd">Дескриптор окна.</param>
        private string GetProcessesTitleHWND(IntPtr hWnd)
        {
            uint processId = 0;
            GetWindowThreadProcessId(hWnd, out processId);
            if (processId == 0)
            {
                return string.Empty;
            }

            return GetProcessesTitle(processId);
        }

        /// <summary>Возвращает имя процесса по его PID (в нижнем регистре).</summary>
        /// <param name="processId">Идентификатор процесса.</param>
        private string GetProcessesTitle(uint processId)
        {
            try
            {
                Process process = Process.GetProcessById((int)processId);
                return process.ProcessName.ToLower();
            }
            catch
            {
                return string.Empty;
            }
        }

        /// <summary>Возвращает имя класса окна.</summary>
        /// <param name="hWnd">Дескриптор окна.</param>
        private string GetWindowClass(IntPtr hWnd)
        {
            StringBuilder className = new StringBuilder(256);
            GetClassName(hWnd, className, className.Capacity);
            return className.ToString();
        }

        /// <summary>
        /// Удаляет окно из всех коллекций (для переиспользования hWnd).
        /// </summary>
        private void RemoveWindow(IntPtr hWnd)
        {
            openedWindow.Remove(hWnd);

            WindowListItem item = null;

            foreach (WindowListItem x in detectedWindows)
            {
                if (x.HWND == hWnd)
                {
                    item = x;
                    break;
                }
            }

            if (item != null)
            {
                detectedWindows.Remove(item);
                DeleteWindowDetected?.Invoke(item);
                Debug.WriteLine($"Окно уничтожено и удалено из списков: HWND: {hWnd}");
            }
        }

        /// <summary>
        /// Список обнаруженных окон: HWND и заголовок.
        /// </summary>
        internal sealed class WindowListItem
        {
            internal IntPtr HWND
            {
                get;
            }
            internal string Title
            {
                get;
            }
            internal WindowListItem(IntPtr hWnd, string title)
            {
                HWND = hWnd;
                Title = title;
            }
            public override string ToString()
            {
                return Title;
            }
        }
    }
}