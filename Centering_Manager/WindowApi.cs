using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
using static Centering_Manager.Program;

namespace Centering_Manager
{
    /// <summary>
    /// Предоставляет обертки над функциями, структурами и константами Win32 API для работы с окнами.
    /// </summary>
    internal class WindowApi
    {
        /// <summary>Код события: создания нового окна или элемента интерфейса.</summary>
        internal const uint EVENT_OBJECT_CREATE = 0x8000;

        /// <summary>Код события: смены активного окна переднего плана (Foreground).</summary>
        internal const uint EVENT_SYSTEM_FOREGROUND = 0x0003;

        /// <summary>Код события: скрытия окна системой.</summary>
        internal const uint EVENT_OBJECT_CLOAKED = 0x8017;

        /// <summary>Код события: отображение скрытого окна.</summary>
        internal const uint EVENT_OBJECT_SHOW = 0x8002;

        /// <summary>Код события: уничтожения (закрытия) окна.</summary>
        internal const uint EVENT_OBJECT_DESTROY = 0x8001;

        /// <summary>Код события: изменения размера или положение окна.</summary>
        internal const uint EVENT_OBJECT_IME_CHANGE = 0x8029;

        /// <summary>Код события: изменения местоположения, формы или размеров окна.</summary>
        internal const uint EVENT_OBJECT_LOCATIONCHANGE = 0x800B;

        /// <summary>Код события: захвата фокуса или начала перетаскивания окна.</summary>
        internal const uint EVENT_SYSTEM_CAPTURESTART = 0x0008;

        /// <summary>Код события: потери захвата фокуса или завершения перетаскивания окна.</summary>
        internal const uint EVENT_SYSTEM_CAPTUREEND = 0x0009;

        /// <summary>Константа для получения дескриптора окна-владельца (родительского окна верхнего уровня).</summary>
        internal const uint GW_OWNER = 4;

        /// <summary>Флаг асинхронного перехвата событий без внедрения DLL в чужой процесс.</summary>
        internal const uint WINEVENT_OUTOFCONTEXT = 0x0000;

        /// <summary>Флаг игнорирования событий, созданных собственным процессом.</summary>
        internal const uint WINEVENT_SKIPOWNPROCESS = 0x0002;

        /// <summary>Параметр для получения ширины основного экрана в пикселях.</summary>
        internal const int SM_CXSCREEN = 0;

        /// <summary>Параметр для получения высоты основного экрана в пикселях.</summary>
        internal const int SM_CYSCREEN = 1;

        /// <summary>Флаг сохранения текущего Z-порядка (глубины) окна при изменении позиции.</summary>
        internal const uint SWP_NOZORDER = 0x0004;

        /// <summary>Флаг сохранения текущих размеров окна (игнорирует параметры ширины и высоты).</summary>
        internal const uint SWP_NOSIZE = 0x0001;

        /// <summary>Флаг, запрещающий активацию (перехват фокуса) окна при изменении его позиции или размера.</summary>
        internal const uint SWP_NOACTIVATE = 0x0010;

        /// <summary>Атрибут для проверки, скрыто ли окно композитором рабочего стола.</summary>
        internal const int DWMWA_CLOAKED = 14;

        /// <summary>Код успешного выполнения операции Win32 API.</summary>
        internal const int S_OK = 0;

        /// <summary>Флаг для получения или изменения расширенных стилей окна.</summary>
        internal const int GWL_EXSTYLE = -20;

        /// <summary>Стиль окна, предназначенного в качестве плавающей панели инструментов.</summary>
        internal const long WS_EX_TOOLWINDOW = 0x00000080L;

        /// <summary>Стиль принудительного отображения окна на панели задач.</summary>
        internal const long WS_EX_APPWINDOW = 0x00040000L;

        /// <summary>Стиль окна, которое не становится активным при клике пользователя.</summary>
        internal const long WS_EX_NOACTIVATE = 0x08000000L;

        /// <summary>Восстанавливает окно из свернутого или развернутого на весь экран состояния.</summary>
        internal const int SW_RESTORE = 9;

        /// <summary>Код сообщения Windows, приходящего при нажатии зарегистрированной горячей клавиши.</summary>
        internal const int WM_HOTKEY = 0x0312;

        /// <summary>Модификатор клавиши Alt.</summary>
        internal const uint MOD_ALT = 0x0001;

        /// <summary>Модификатор клавиши Ctrl.</summary>
        internal const uint MOD_CONTROL = 0x0002;

        /// <summary>Модификатор клавиши Shift.</summary>
        internal const uint MOD_SHIFT = 0x0004;

        /// <summary>Модификатор клавиши Win.</summary>
        internal const uint MOD_WIN = 0x0008;

        /// <summary>Флаг, запрещающий повторное срабатывание события при удержании клавиш.</summary>
        internal const uint MOD_NOREPEAT = 0x4000;

        /// <summary>Флаг, указывающий, что свернутое окно перед сворачиванием было развернуто на весь экран.</summary>
        internal const uint WPF_RESTORETOMAXIMIZED = 0x0002;

        /// <summary>
        /// Определяет прямоугольную область по координатам верхнего левого и нижнего правого углов.
        /// </summary>
        [StructLayout(LayoutKind.Sequential)]
        internal struct RECT
        {
            /// <summary>X-координата левого верхнего угла.</summary>
            internal int Left;
            /// <summary>Y-координата левого верхнего угла.</summary>
            internal int Top;
            /// <summary>X-координата правого нижнего угла.</summary>
            internal int Right;
            /// <summary>Y-координата правого нижнего угла.</summary>
            internal int Bottom;
        }

        /// <summary>
        /// Содержит информацию о расположении окна на экране (свернутом, развернутом и обычном).
        /// <br/>
        /// Позволяет получить свойства (флаги) окна.
        /// </summary>
        [StructLayout(LayoutKind.Sequential)]
        private struct WINDOWPLACEMENT
        {
            /// <summary>Размер структуры в байтах.</summary>
            internal uint length;
            /// <summary>Флаги, управляющие положением свернутого окна и способом его восстановления.</summary>
            internal uint flags;
            /// <summary>Текущее состояние отображения окна (свернуто, развернуто, нормально).</summary>
            internal uint showCmd;
            /// <summary>Координаты верхнего левого угла окна в свернутом состоянии.</summary>
            internal System.Drawing.Point ptMinPosition;
            /// <summary>Координаты верхнего левого угла окна в развернутом состоянии.</summary>
            internal System.Drawing.Point ptMaxPosition;
            /// <summary>Координаты окна в нормальном (восстановленном) состоянии.</summary>
            internal RECT rcNormalPosition;
            /// <summary>Координаты окна в пространстве устройства.</summary>
            internal RECT rcDevice;
        }

        /// <summary>
        /// Делегат функции обратного вызова для обработки системных событий окон.
        /// </summary>
        /// <param name="hWinEventHook">Дескриптор установленного перехватчика (хука) событий.</param>
        /// <param name="Event">Идентификатор произошедшего события.</param>
        /// <param name="hWnd">Дескриптор окна, сгенерировавшего событие.</param>
        /// <param name="idObject">Идентификатор объекта внутри окна.</param>
        /// <param name="idChild">Идентификатор дочернего элемента.</param>
        /// <param name="dwEventThread">Идентификатор потока, вызвавшего событие.</param>
        /// <param name="dwmsEventTime">Время возникновения события в миллисекундах.</param>
        public delegate void Wineventproc(IntPtr hWinEventHook, uint Event, IntPtr hWnd, int idObject, int idChild, uint dwEventThread, uint dwmsEventTime);

        /// <summary>
        /// Делегат функции обратного вызова для перебора окон верхнего уровня.
        /// </summary>
        /// <param name="hWnd">Дескриптор текущего проверяемого окна.</param>
        /// <param name="lParam">Пользовательский параметр, переданный в EnumWindows.</param>
        /// <returns><c>true</c> для продолжения перебора; <c>false</c> для остановки.</returns>
        public delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);

        /// <summary>
        /// Устанавливает перехватчик (хук) для отслеживания системных событий окон.
        /// </summary>
        [DllImport("user32.dll")]
        internal static extern IntPtr SetWinEventHook(uint eventMin, uint eventMax, IntPtr hmodWinEventProc, Wineventproc lpfnWinEventProc, uint idProcess, uint idThread, uint dwFlags);

        /// <summary>
        /// Удаляет ранее установленный перехватчик (хук) системных событий.
        /// </summary>
        [DllImport("user32.dll")]
        internal static extern bool UnhookWinEvent(IntPtr hWinEventHook);

        /// <summary>
        /// Перечисляет все окна верхнего уровня на экране, передавая их дескрипторы в функцию обратного вызова.
        /// </summary>
        [DllImport("user32.dll")]
        internal static extern bool EnumWindows(EnumWindowsProc enumProc, IntPtr lParam);

        /// <summary>
        /// Извлекает текст заголовка указанного окна.
        /// </summary>
        [DllImport("user32.dll", CharSet = CharSet.Auto)]
        internal static extern int GetWindowText(IntPtr hWnd, StringBuilder lpString, int nMaxCount);

        /// <summary>
        /// Возвращает длину текста заголовка окна в символах.
        /// </summary>
        [DllImport("user32.dll")]
        internal static extern int GetWindowTextLength(IntPtr hWnd);

        /// <summary>
        /// Извлекает дескриптор окна, связанного с указанным окном.
        /// </summary>
        [DllImport("user32.dll")]
        internal static extern IntPtr GetWindow(IntPtr hWnd, uint uCmd);

        /// <summary>
        /// Получает идентификатор процесса (PID) и потока, создавших указанное окно.
        /// </summary>
        [DllImport("user32.dll")]
        internal static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint lpdwProcessId); 

        /// <summary>
        /// Изменяет позицию и размеры указанного окна.
        /// </summary>
        [DllImport("user32.dll")]
        internal static extern bool MoveWindow(IntPtr hWnd, int X, int Y, int nWidth, int nHeight, bool bRepaint);

        /// <summary>
        /// Изменяет размер, позицию и Z-порядок дочернего, всплывающего или окна верхнего уровня.
        /// </summary>
        [DllImport("user32.dll")]
        internal static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int X, int Y, int cx, int cy, uint uFlags);

        /// <summary>
        /// Устанавливает состояние отображение указанного окна (свернуть, развернуть, восстановить).
        /// </summary>
        [DllImport("user32.dll")]
        internal static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);

        /// <summary>
        /// Возвращает дескриптор активного окна переднего плана, с которым сейчас работает пользователь.
        /// </summary>
        [DllImport("user32.dll")]
        internal static extern IntPtr GetForegroundWindow();

        /// <summary>
        /// Определяет состояние видимости указанного окна.
        /// </summary>
        [DllImport("user32.dll")]
        internal static extern bool IsWindowVisible(IntPtr hWnd);

        /// <summary>
        /// Проверяет скрыто ли окно системой.
        /// </summary>
        [DllImport("dwmapi.dll")]
        internal static extern int DwmGetWindowAttribute(IntPtr hwnd, int dwAttribute, out int pvAttribute, int cbAttribute);

        /// <summary>
        /// Извлекает дескриптор окна верхнего уровня, имя класса и заголовок которого совпадают с указанными.
        /// </summary>
        [DllImport("user32.dll")]
        internal static extern IntPtr FindWindow(StringBuilder lpClassName, StringBuilder lpWindowName);

        /// <summary>
        /// Получает имя системного класса, к которому принадлежит указанное окно.
        /// </summary>
        [DllImport("user32.dll")]
        internal static extern IntPtr GetClassName(IntPtr hWnd, StringBuilder lpClassName, int nMaxCount);

        /// <summary>
        /// Проверяет, развернуто ли окно на весь экран (Maximized).
        /// </summary>
        [DllImport("user32.dll")]
        internal static extern bool IsZoomed(IntPtr hWnd);

        /// <summary>
        /// Проверяет, свернуто ли окно в панель задач.
        /// </summary>
        [DllImport("user32.dll")]
        internal static extern bool IsIconic(IntPtr hWnd);

        /// <summary>
        /// Определяет, является ли переданный дескриптор существующим окном.
        /// </summary>
        [DllImport("user32.dll")]
        internal static extern bool IsWindow(IntPtr hWnd);

        /// <summary>
        /// Извлекает дескриптор родительского окна или окна-владельца.
        /// </summary>
        [DllImport("user32.dll")]
        internal static extern IntPtr GetParent(IntPtr hWnd);

        /// <summary>
        /// Получает координаты ограничивающего прямоугольника окна относительно левого верхнего угла экрана.
        /// </summary>
        [DllImport("user32.dll")]
        internal static extern bool GetWindowRect(IntPtr hwnd, out RECT lpRect);

        /// <summary>
        /// Получает системные параметры и размеры элементов интерфейса (например, ширину или высоту экрана).
        /// </summary>
        [DllImport("user32.dll")]
        internal static extern int GetSystemMetrics(int nIndex);

        /// <summary>
        /// Регистрирует глобальное сочетание горячих клавиш на уровне всей системы.
        /// </summary>
        [DllImport("user32.dll")]
        internal static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

        /// <summary>
        /// Освобождает ранее зарегистрированное глобальное сочетание клавиш.
        /// </summary>
        [DllImport("user32.dll")]
        internal static extern bool UnregisterHotKey(IntPtr hWnd, int id);

        /// <summary>
        /// Получает 32-битное значение атрибута окна (для x86 систем).
        /// </summary>
        [DllImport("user32.dll", EntryPoint = "GetWindowLongW")]
        private static extern int GetWindowLong32(IntPtr hWnd, int nIndex);

        /// <summary>
        /// Получает 64-битное значение атрибута окна (для x64 систем).
        /// </summary>
        [DllImport("user32.dll", EntryPoint = "GetWindowLongPtrW")]
        private static extern IntPtr GetWindowLongPtr64(IntPtr hWnd, int nIndex);

        /// <summary>
        /// Извлекает состояние отображения и координаты восстановленной, свернутой и развернутой позиций окна.
        /// </summary>
        [DllImport("user32.dll")]
        private static extern bool GetWindowPlacement(IntPtr hWnd, ref WINDOWPLACEMENT lpwndpl);

        /// <summary>
        /// Универсально получает информацию об указанном окне (стили, данные) независимо от разрядности ОС (x86/x64).
        /// </summary>
        /// <param name="hWnd">Дескриптор окна.</param>
        /// <param name="nIndex">Флаг получаемого значения.</param>
        /// <returns>Запрошенное значение в виде указателя IntPtr.</returns>
        internal static IntPtr GetWindowLongPtr(IntPtr hWnd, int nIndex)
        {
            if (IntPtr.Size == 8)
            {
                return GetWindowLongPtr64(hWnd, nIndex);
            }
            else
            {
                return new IntPtr(GetWindowLong32(hWnd, nIndex));
            }
        }

        /// <summary>
        /// Получает флаги состояния и расположения окна из структуры <see cref="WINDOWPLACEMENT"/>.
        /// </summary>
        /// <param name="hWnd">Дескриптор проверяемого окна.</param>
        /// <returns>Битовая маска флагов окна или 0, если получить данные не удалось.</returns>
        internal static uint GetWindowPlacementFlag(IntPtr hWnd)
        {
            WINDOWPLACEMENT placement = new WINDOWPLACEMENT();
            placement.length = (uint)Marshal.SizeOf<WINDOWPLACEMENT>();

            if (GetWindowPlacement(hWnd, ref placement))
            {
                return placement.flags;
            }

            return 0;
        }
    }
}