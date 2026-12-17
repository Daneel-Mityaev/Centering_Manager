using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Diagnostics;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using static Centering_Manager.NewWindowCenterer;
using static Centering_Manager.Program;
using static Centering_Manager.WindowApi;
using static System.Windows.Forms.VisualStyles.VisualStyleElement.Button;

namespace Centering_Manager
{
    /// <summary>
    /// Главная форма приложения, отвечающая за пользовательский интерфейс, управление режимами центрирования и списком исключений.
    /// </summary>
    public partial class Form1 : Form
    {
        /// <summary>Экземпляр класса, реализующего основную логику отслеживания и центрирования окон.</summary>
        internal NewWindowCenterer newWindowCenterer = new NewWindowCenterer();

        /// <summary>Предыдущий выбранный индекс в списке открытых окон (для снятия выделения при повторном клике).</summary>
        private int listBox1OldIndex = -1;

        /// <summary>Предыдущий выбранный индекс в списке исключений (для снятия выделения при повторном клике).</summary>
        private int listBox2OldIndex = -1;

        /// <summary>
        /// Инициализирует компоненты формы, настраивает элементы управления и подписывается на события.
        /// </summary>
        public Form1()
        {
            InitializeComponent();
            this.FormBorderStyle = FormBorderStyle.FixedSingle;
            this.MaximizeBox = false;
            //this.MinimizeBox = false;
            this.Text = "Центровщик";
            this.StartPosition = FormStartPosition.CenterScreen;
            newWindowCenterer.NewWindowDetected += OnNewWindow;
            newWindowCenterer.DeleteWindowDetected += OnDeleteWindow;
            checkBoxText();
            button1.Text = "В исключение";
            button2.Text = "+";
            button2.Font = new Font(button2.Font.Name, 16);
            button3.Text = "\u2212";
            button3.Font = new Font(button3.Font.Name, 16);

            listBox1.Items.Clear();
            listBox2.Items.Clear();
            foreach (string title in newWindowCenterer.IgnoredUserProcesses)
            {
                listBox2.Items.Add(title);
            }

            listBox1.ContextMenuStrip = contextMenuStrip1;
            listBox2.ContextMenuStrip = contextMenuStrip2;

            label1.Text = "Способы центрирования:";
            label2.Text = "Открытые/центрированные приложения:";
            label3.Text = "Список исключенных приложений:";

            button1.Visible = false;
        }

        /// <summary>
        /// Обновляет текст переключателей CheckBox в зависимости от их текущего состояния.
        /// </summary>
        private void checkBoxText()
        {
            if(checkBox2.Checked)
            {
                checkBox2.Text = "Выключить центрирование (через хук)";
            }
            else if (!checkBox2.Checked)
            {
                checkBox2.Text = "Включить центрирование (через хук)";
            }

            if(checkBox1.Checked)
            {
                checkBox1.Text = "Выключить центрирование (через опрос)";
            }
            else if(!checkBox1.Checked)
            {
                checkBox1.Text = "Включить центрирование (через опрос)";
            }   
        }
        private void Form1_Load(object sender, EventArgs e)
        {

        }

        /// <summary>
        /// Обработчик события обнаружения нового окна: добавляет его в список на форме.
        /// </summary>
        /// <param name="item">Элемент списка, содержащий информацию об окне.</param>
        private void OnNewWindow(NewWindowCenterer.WindowListItem item)
        {
            if (item.Title.Length > 0)
            {
                listBox1.Items.Add(item);
            }
        }

        /// <summary>
        /// Обработчик события закрытия окна: удаляет его из списка на форме.
        /// </summary>
        /// <param name="item">Элемент списка, содержащий информацию об окне.</param>
        private void OnDeleteWindow(NewWindowCenterer.WindowListItem item)
        {
            if (item.Title.Length > 0)
            {
                listBox1.Items.Remove(item);
            }
        }

        /// <summary>
        /// Включает или отключает режим центрирования окон через периодический опрос (Polling).
        /// </summary>
        private void checkBox1_CheckedChanged(object sender, EventArgs e)
        {
            if (newWindowCenterer != null)
            {
                if (checkBox1.Checked)
                {
                    checkBox2.Checked = false;
                    Debug.WriteLine($"Центрирование включено");
                }
                else
                {
                    Debug.WriteLine($"Центрирование отключено");
                }

                newWindowCenterer.IsCenteringEnabledPolling = checkBox1.Checked;
            }
            checkBoxText();
        }

        /// <summary>
        /// Включает или отключает режим центрирования окон через системный перехватчик (хук) событий (WinEventHook).
        /// </summary>
        private void checkBox2_CheckedChanged(object sender, EventArgs e)
        {
            if (newWindowCenterer != null)
            {
                if (newWindowCenterer.IsCenteringEnabledHook != checkBox2.Checked)
                {
                    newWindowCenterer.IsCenteringEnabledHook = checkBox2.Checked;
                }

                if (checkBox2.Checked)
                {
                    checkBox1.Checked = false;
                    
                }
            }
            checkBoxText();
        }

        /// <summary>
        /// Позволяет снять выделение со строки в списке открытых окон при повторном клике по ней.
        /// </summary>
        private void listBox1_SelectedIndexChanged(object sender, EventArgs e)
        {
            if(listBox1.SelectedIndex == listBox1OldIndex)
            {
                listBox1.SelectedIndex = -1;
            }
            else
            {
                listBox1OldIndex = listBox1.SelectedIndex;
            }
        }

        /// <summary>
        /// Позволяет снять выделение со строки в списке исключений при повторном клике по ней.
        /// </summary>
        private void listBox2_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (listBox2.SelectedIndex == listBox2OldIndex)
            {
                listBox2.SelectedIndex = -1;
            }
            else
            {
                listBox2OldIndex = listBox2.SelectedIndex;
            }
        }

        /// <summary>
        /// Обработчик нажатия кнопки добавления выбранного окна в список исключений.
        /// </summary>
        private void button1_Click(object sender, EventArgs e)
        {
            AddToIgnoredUserProcesses();
        }

        /// <summary>
        /// Добавляет имя процесса, введенное вручную в текстовое поле, в список исключений.
        /// </summary>
        private void button2_Click(object sender, EventArgs e)
        {
            string selectedProcess = textBox1.Text.Trim().ToLower();

            if (selectedProcess != "" && selectedProcess != null)
            {
                if (!listBox2.Items.Contains(selectedProcess))
                {
                    newWindowCenterer.AddToIgnoredUserProcesses(selectedProcess);
                    listBox2.Items.Add(selectedProcess);
                    textBox1.Clear();
                }
            }
        }

        /// <summary>
        /// Обработчик нажатия кнопки удаления выбранного процесса из списка исключений.
        /// </summary>
        private void button3_Click(object sender, EventArgs e)
        {
            RemoveToIgnoredUserProcesses();
        }

        /// <summary>
        /// Отменяет открытие контекстного меню для списка окон, если ни один элемент не выбран.
        /// </summary>
        private void contextMenuStrip1_Opening(object sender, CancelEventArgs e)
        {
            if (listBox1.SelectedItem == null)
            {
                e.Cancel = true;
            }
        }

        /// <summary>
        /// Отменяет открытие контекстного меню для списка исключений, если ни один элемент не выбран.
        /// </summary>
        private void contextMenuStrip2_Opening(object sender, CancelEventArgs e)
        {
            if (listBox2.SelectedItem == null)
            {
                e.Cancel = true;
            }
        }

        /// <summary>
        /// Обработчик клика по элементам контекстного меню списка открытых окон.
        /// </summary>
        private void contextMenuStrip1_ItemClicked(object sender, ToolStripItemClickedEventArgs e)
        {
            
        }

        /// <summary>
        /// Принудительно перемещает выбранное в списке окн в центр экрана.
        /// <br/>
        /// Нужно, чтобы пользователь мог центрировать уже открытое приложение.
        /// </summary>
        private void вЦентрЭкранаToolStripMenuItem_Click(object sender, EventArgs e)
        {
            if (listBox1.SelectedItem != null)
            {
                if (listBox1.SelectedIndex >= 0)
                {
                    if (listBox1.SelectedItem is NewWindowCenterer.WindowListItem selected)
                    {
                        newWindowCenterer.RecenterWindow(selected.HWND);
                    }
                    listBox1.SelectedIndex = -1;
                }
            }
        }

        /// <summary>
        /// Добавляет выбранное окно в список исключений через пункт контекстного меню.
        /// </summary>
        private void вИключениеToolStripMenuItem_Click(object sender, EventArgs e)
        {
            AddToIgnoredUserProcesses();
        }

        /// <summary>
        /// Отображает диалоговое окно с подробной технической информацией о выбранном в списке окне.
        /// </summary>
        private void подробнееToolStripMenuItem_Click(object sender, EventArgs e)
        {
            if (listBox1.SelectedItem != null)
            {
                if (listBox1.SelectedIndex >= 0)
                {
                    if (listBox1.SelectedItem is NewWindowCenterer.WindowListItem selected)
                    {
                        listBox1.SelectedIndex = -1;
                        string infoText = newWindowCenterer.GetWindowInformation(selected.HWND, selected.Title);

                        MessageBox.Show(infoText, "Информация об окне", MessageBoxButtons.OK, MessageBoxIcon.None);
                    }
                }
            }
        }

        /// <summary>
        /// Удаляет выбранное окно из списка исключений через пункт контекстного меню.
        /// </summary>
        private void убратьИзИсключенияToolStripMenuItem_Click(object sender, EventArgs e)
        {
            RemoveToIgnoredUserProcesses();
        }

        /// <summary>
        /// Добавляет процесс выбранного в списке окна в пользовательский список исключений и обновляет интерфейс.
        /// </summary>
        private void AddToIgnoredUserProcesses()
        {
            if (listBox1.SelectedItem != null)
            {
                if (listBox1.SelectedIndex >= 0)
                {
                    if (listBox1.SelectedItem is NewWindowCenterer.WindowListItem selected)
                    {
                        listBox2.Items.Add(newWindowCenterer.AddToIgnoredUserProcesses(selected.HWND));
                    }
                }
            }
        }
       
        /// <summary>
        /// Удаляет выбранный процесс из пользовательского списка исключений и обновляет интерфейс.
        /// </summary>
        private void RemoveToIgnoredUserProcesses()
        {
            if (listBox2.SelectedIndex >= 0)
            {
                string selectedProcess = listBox2.SelectedItem.ToString();

                newWindowCenterer.RemoveToIgnoredUserProcesses(selectedProcess);

                listBox2.Items.Remove(selectedProcess);
            }
        }

        /// <summary>
        /// Освобождает системные ресурсы и снимает перехватчики (хуки) при закрытии формы.
        /// </summary>
        private void Form1_FormClosed(object sender, FormClosedEventArgs e)
        {
            newWindowCenterer.OnClosing();
        }
    }
}