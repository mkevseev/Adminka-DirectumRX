using Microsoft.OData.Edm;
using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Windows.Forms;
using System.Xml.Linq;
using Админка_RX;
using Админка_RX.Классы;
using static Админка_RX.Классы.MetadataRX;
using static Мониторинг.Resources.Функции.Диалоги;

namespace Мониторинг.Resources.Функции
{
    internal class Диалоги
    {
        readonly Админка_RX.Properties.Settings Параметры = Админка_RX.Properties.Settings.Default;

        private static string _результат;
        public string Результат
        {
            get { return _результат; }
        }

        private static Form _form;
        public Form Form
        {
            get { return _form; }
            set { _form = value; }
        }

        // ---------- Служебные методы ----------

        private static Form СоздатьФорму(string заголовок)
        {
            return new Form
            {
                Text = заголовок,
                StartPosition = FormStartPosition.CenterScreen,
                TopMost = true,
                BackColor = Color.FromArgb(240, 240, 245)
            };
        }

        // Подгоняет размер под содержимое, но не даёт вылезти за экран
        private static Size ПодогнатьРазмер(Size желаемый)
        {
            Rectangle рабочая = Screen.PrimaryScreen.WorkingArea;

            int ширина = Math.Min(желаемый.Width + 40, рабочая.Width - 60);
            int высота = Math.Min(желаемый.Height + 40, рабочая.Height - 140);

            return new Size(Math.Max(ширина, 300), Math.Max(высота, 150));
        }

        private static Button СоздатьКнопку(string text, Action onClick)
        {
            Button btn = new Button
            {
                Text = text,
                AutoSize = true,
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand,
                Margin = new Padding(8),
                Font = new Font("Segoe UI", 10F, FontStyle.Regular),
                TextAlign = ContentAlignment.MiddleCenter,
                MinimumSize = new Size(120, 45),
                BackColor = Color.White,
                ForeColor = Color.FromArgb(60, 60, 60)
            };
            btn.FlatAppearance.BorderSize = 1;
            btn.FlatAppearance.BorderColor = Color.FromArgb(200, 200, 200);

            btn.MouseEnter += (s, e) =>
            {
                btn.FlatAppearance.BorderColor = Color.FromArgb(100, 149, 237);
                btn.BackColor = Color.FromArgb(245, 250, 255);
            };
            btn.MouseLeave += (s, e) =>
            {
                btn.FlatAppearance.BorderColor = Color.FromArgb(200, 200, 200);
                btn.BackColor = Color.White;
            };
            btn.Click += (s, e) => onClick();

            return btn;
        }

        public static Диалоги Создать(string nameForm)
        {
            var dialog = new Диалоги();
            _form = СоздатьФорму(nameForm);
            return dialog;
        }

        // ---------- Диалог выбора кнопок ----------

        public static string Выбрать(string nameForm, IEnumerable<string> entities)
        {
            string результат = null;
            _результат = null;

            using (Form form = СоздатьФорму(nameForm))
            {
                FlowLayoutPanel panel = new FlowLayoutPanel
                {
                    Dock = DockStyle.Fill,
                    WrapContents = true,
                    AutoScroll = true,
                    Padding = new Padding(16),
                    FlowDirection = FlowDirection.LeftToRight
                };

                foreach (string text in entities)
                {
                    Button btn = СоздатьКнопку(text, delegate
                    {
                        результат = text;
                        _результат = text;
                        form.Close();
                    });
                    panel.Controls.Add(btn);
                }

                form.Controls.Add(panel);
                ПодогнатьРазмерПодКнопки(form, panel);

                form.ShowDialog();   // форма диспозится через using — утечек нет
            }

            return результат;        // null = пользователь просто закрыл окно
        }

        // Считает, как кнопки лягут по строкам, и подгоняет окно
        private static void ПодогнатьРазмерПодКнопки(Form form, FlowLayoutPanel panel)
        {
            panel.PerformLayout();

            int maxW = 0, maxH = 0;
            List<int> ширины = new List<int>();

            foreach (Control c in panel.Controls)
            {
                Size s = c.Width > 0 ? c.Size : c.GetPreferredSize(Size.Empty);
                ширины.Add(s.Width + c.Margin.Horizontal);
                if (s.Width > maxW) maxW = s.Width;
                if (s.Height > maxH) maxH = s.Height;
            }

            if (ширины.Count == 0)
            {
                form.ClientSize = ПодогнатьРазмер(new Size(300, 120));
                return;
            }

            Rectangle рабочая = Screen.PrimaryScreen.WorkingArea;

            // Хотим до 3 кнопок в ряд, но не шире 80% экрана и не уже самой широкой кнопки
            int желаемаяШирина = Math.Min(maxW * 3, рабочая.Width * 4 / 5);
            желаемаяШирина = Math.Max(желаемаяШирина, maxW + panel.Padding.Horizontal + 40);

            int доступноПодКнопки = желаемаяШирина - panel.Padding.Horizontal;
            int строк = 1, строкаТекущая = 0;

            foreach (int w in ширины)
            {
                if (строкаТекущая > 0 && строкаТекущая + w > доступноПодКнопки)
                {
                    строк++;
                    строкаТекущая = 0;
                }
                строкаТекущая += w;
            }

            int межстрочный = panel.Controls[0].Margin.Vertical;
            int высота = строк * (maxH + межстрочный) + panel.Padding.Vertical + 10;

            form.MinimumSize = new Size(Math.Min(maxW + panel.Padding.Horizontal + 40, желаемаяШирина), 120);
            form.ClientSize = ПодогнатьРазмер(new Size(желаемаяШирина, высота));
        }

        // ---------- Диалог редактирования ячейки ----------

        public static void Выбрать(string nameForm, ТипВвода типВвода, object oldValue, DataGridViewCell Cell, string имяКнопки = "Изменить")
        {
            _результат = string.Empty;

            bool isEdit = false;

            using (Form form = СоздатьФорму(nameForm))
            {
                TableLayoutPanel layout = new TableLayoutPanel
                {
                    Dock = DockStyle.Fill,
                    ColumnCount = 1,
                    Padding = new Padding(10)
                };
                layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

                Control реквизит = СоздатьРеквизит(типВвода, oldValue, Cell);
                layout.Controls.Add(реквизит, 0, 0);
                layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));

                if (!string.IsNullOrEmpty(имяКнопки))
                {
                    Button button = new Button { Text = имяКнопки, AutoSize = true, Margin = new Padding(8), Anchor = AnchorStyles.None };
                    button.Click += (sender, e) =>
                    {
                        _результат = Cell.Value != null ? Cell.Value.ToString() : string.Empty;
                        isEdit = true;
                        form.Close();
                    };
                    layout.Controls.Add(button, 0, 1);
                    layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
                }

                form.Controls.Add(layout);

                // Один расчёт размера вместо двух — по содержимому таблицы
                form.ClientSize = ПодогнатьРазмер(layout.GetPreferredSize(Size.Empty));

                // Откат значения, если вышли без «Изменить» — теперь работает и без кнопки
                form.FormClosing += (sender, e) => { if (!isEdit) Cell.Value = oldValue; };

                form.ShowDialog();
            }
        }

        // ---------- Диалог «Выбор» с произвольным контролом ----------

        public static string Выбрать(Control реквизит, string имяКнопки)
        {
            _результат = null;

            using (Form form = СоздатьФорму("Выбор"))
            {
                TableLayoutPanel layout = new TableLayoutPanel
                {
                    Dock = DockStyle.Fill,
                    ColumnCount = 1,
                    Padding = new Padding(10)
                };
                layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

                реквизит.Dock = DockStyle.Fill;
                layout.Controls.Add(реквизит, 0, 0);
                layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));

                if (!string.IsNullOrEmpty(имяКнопки))
                {
                    Button button = new Button { Text = имяКнопки, AutoSize = true, Margin = new Padding(8), Anchor = AnchorStyles.None };
                    button.Click += (sender, e) => form.Close();
                    layout.Controls.Add(button, 0, 1);
                    layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
                }

                form.Controls.Add(layout);
                form.ClientSize = ПодогнатьРазмер(layout.GetPreferredSize(Size.Empty));

                // Результат читаем в любом случае, а не только при наличии кнопки
                form.FormClosing += (sender, e) => { _результат = реквизит.Text; };

                form.ShowDialog();
            }

            return _результат;
        }

        // ---------- Фабрика реквизита ----------

        private static Control СоздатьРеквизит(ТипВвода типВвода, object oldValue, DataGridViewCell Cell)
        {
            switch (типВвода)
            {
                case ТипВвода.Guid:
                    {
                        MaskedTextBox mask = new MaskedTextBox
                        {
                            Mask = "&&&&&&&&-&&&&-&&&&-&&&&-&&&&&&&&&&&&",
                            Text = oldValue != null ? oldValue.ToString() : null,
                            Dock = DockStyle.Fill,
                            MinimumSize = new Size(380, 0)
                        };
                        mask.TextChanged += (s, e) => { Cell.Value = mask.Text; };
                        return mask;
                    }

                case ТипВвода.Int32:
                case ТипВвода.Int64:
                case ТипВвода.String:
                case ТипВвода.Double:
                    {
                        TextBox box = new TextBox
                        {
                            Dock = DockStyle.Fill,
                            MinimumSize = new Size(380, 0),
                            Text = oldValue != null ? oldValue.ToString() : null
                        };
                        box.KeyPress += (s, e) => ФильтрацияВвода(box, типВвода, e);
                        box.TextChanged += (s, e) => { Cell.Value = box.Text; };
                        return box;
                    }

                case ТипВвода.Boolean:
                    {
                        CheckBox checkBox = new CheckBox
                        {
                            ThreeState = true,
                            AutoSize = true,
                            Margin = new Padding(8),
                            Padding = new Padding(4)
                        };

                        if (oldValue != null)
                        {
                            bool chec = bool.Parse(oldValue.ToString());
                            checkBox.CheckState = chec ? CheckState.Checked : CheckState.Unchecked;
                        }
                        else
                        {
                            checkBox.CheckState = CheckState.Indeterminate;
                        }

                        checkBox.CheckStateChanged += (s, e) =>
                        {
                            if (checkBox.CheckState == CheckState.Indeterminate)
                                Cell.Value = null;
                            else
                                Cell.Value = checkBox.Checked;
                        };

                        return checkBox;
                    }

                case ТипВвода.DateTimeOffset:
                    {
                        DateTimeOffset исходное = DateTimeOffset.Now;
                        if (oldValue != null)
                            исходное = DateTimeOffset.Parse(oldValue.ToString());

                        NewDateTimePicker дата = new NewDateTimePicker
                        {
                            Format = DateTimePickerFormat.Custom,
                            // было hh — это 12-часовой формат, из-за него «прыгало» время
                            CustomFormat = "dd.MM.yyyy HH:mm:ss",
                            DateTimeOffsetValue = исходное,
                            OffsetValue = исходное.Offset,
                            Value = исходное.DateTime,
                            Dock = DockStyle.Fill
                        };

                        DateTimePicker время = new DateTimePicker
                        {
                            Format = DateTimePickerFormat.Time,
                            ShowUpDown = true,
                            Value = исходное.DateTime,
                            Dock = DockStyle.Fill
                        };

                        дата.ValueChanged += (s, e) =>
                        {
                            DateTime d = дата.Value;
                            DateTime t = время.Value;
                            DateTime новое = new DateTime(d.Year, d.Month, d.Day, t.Hour, t.Minute, t.Second);
                            if (время.Value != новое) время.Value = новое;
                            Cell.Value = дата.DateTimeOffsetValue;
                        };

                        время.ValueChanged += (s, e) =>
                        {
                            DateTime d = дата.Value;
                            DateTime t = время.Value;
                            DateTime новое = new DateTime(d.Year, d.Month, d.Day, t.Hour, t.Minute, t.Second);
                            if (дата.Value != новое) дата.Value = новое;
                            Cell.Value = дата.DateTimeOffsetValue;
                        };

                        TableLayoutPanel панель = new TableLayoutPanel
                        {
                            Dock = DockStyle.Fill,
                            ColumnCount = 2,
                            AutoSize = true,
                            MinimumSize = new Size(380, 0)
                        };
                        панель.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 70));
                        панель.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 30));
                        панель.Controls.Add(дата, 0, 0);
                        панель.Controls.Add(время, 1, 0);
                        return панель;
                    }

                default:
                    return new TextBox { Dock = DockStyle.Fill };
            }
        }

        // Бывшая логика KeyPress из Реквизитов + починенный MessageBox (теперь только при неудаче)
        private static void ФильтрацияВвода(TextBox box, ТипВвода типВвода, KeyPressEventArgs e)
        {
            if (типВвода == ТипВвода.Int32 || типВвода == ТипВвода.Int64)
            {
                e.Handled = !char.IsControl(e.KeyChar) && !char.IsDigit(e.KeyChar);
                return;
            }

            if (типВвода != ТипВвода.Double)
                return;

            if (e.KeyChar == '.')
                e.KeyChar = ',';

            if (e.KeyChar != (char)22) // 22 = Ctrl+V, вставку обрабатываем отдельно
            {
                e.Handled = !char.IsDigit(e.KeyChar)
                    && (e.KeyChar != ',' || (box.Text.Contains(",") && !box.SelectedText.Contains(",")))
                    && e.KeyChar != (char)Keys.Back
                    && (e.KeyChar != '-' || box.SelectionStart != 0
                                           || (box.Text.Contains("-") && !box.SelectedText.Contains("-")));
                return;
            }

            double d;
            if (double.TryParse(Clipboard.GetText(), out d))
            {
                if (d < 0 && (box.SelectionStart != 0 || (box.Text.Contains("-") && !box.SelectedText.Contains("-"))))
                {
                    e.Handled = true;
                    MessageBox.Show("Отрицательное значение вставить нельзя");
                }
                else if (d - (int)d != 0 && box.Text.Contains(",") && !box.SelectedText.Contains(","))
                {
                    e.Handled = true;
                    MessageBox.Show("В значении уже есть разделитель дробной части");
                }
            }
            else
            {
                e.Handled = true;
                MessageBox.Show("Не удалось вставить содержимое буфера обмена");
            }
        }

        // Обёртка для совместимости: старый класс Реквизиты больше не строит контрол сам,
        // а делегирует фабрике. Требует предварительного вызова Создать(...).
        public class Реквизиты
        {
            public Реквизиты(ТипВвода типВвода, object oldValue, DataGridViewCell Cell)
            {
                if (_form == null)
                    throw new InvalidOperationException("Сначала вызовите Диалоги.Создать(...)");

                Control control = СоздатьРеквизит(типВвода, oldValue, Cell);
                control.Dock = DockStyle.Top;
                _form.Controls.Add(control);
            }
        }

        // Перечисление оставил: если на него есть ссылки в других файлах — не сломаются.
        // Новому коду оно уже не нужно.
        public enum ТипФормы
        {
            Ввод,
            Выбор,
            Фильтр
        }

        // ---------- Окно ожидания ----------

        internal class Ожидание
        {
            public Form form = new Form();
            public ProgressBar progressBar = new ProgressBar();
            public bool close = false;
            public Label label = new Label();

            public Ожидание(int count)
            {
                Создать(count);
            }

            public Ожидание Создать(int count)
            {
                form.Text = "Выбор";
                form.ClientSize = new Size(520, 110);
                form.StartPosition = FormStartPosition.CenterScreen;
                form.BackColor = Color.FromArgb(240, 240, 245);
                form.FormBorderStyle = FormBorderStyle.FixedSingle;
                form.MaximizeBox = false;
                form.FormClosed += Form_FormClosed;

                label.Dock = DockStyle.Top;
                label.Height = 24;
                label.TextAlign = ContentAlignment.MiddleLeft;
                label.Padding = new Padding(10, 6, 10, 0);

                progressBar.Dock = DockStyle.Top;
                progressBar.Minimum = 0;
                progressBar.Maximum = Math.Max(count, 1);
                progressBar.Value = 0;

                // Dock: последний добавленный контрол стыкуется первым,
                // поэтому label ляжет сверху, progressBar — под ним
                form.Controls.Add(progressBar);
                form.Controls.Add(label);

                form.Show();

                return this;
            }

            private void Form_FormClosed(object sender, FormClosedEventArgs e)
            {
                close = true;
            }

            public Ожидание Добавить(int count)
            {
                // Защита от переполнения: раньше при превышении Maximum летело исключение
                if (progressBar.Value < progressBar.Maximum)
                    progressBar.Value = Math.Min(progressBar.Maximum, progressBar.Value + count);
                return this;
            }

            public void Закрыть()
            {
                if (!close && !form.IsDisposed)
                {
                    form.Close();
                }
            }

            public Ожидание Текст(string text)
            {
                label.Text = text;
                return this;
            }
        }

        // ---------- Диалог фильтра ----------

        public class Фильтр
        {
            private readonly IEdmModel _edm;
            private readonly IEdmProperty _property;

            // Цепочка выбранных свойств: Author -> Department -> Name
            private readonly List<IEdmProperty> _path = new List<IEdmProperty>();

            private TableLayoutPanel _pathPanel;
            private TableLayoutPanel _valuePanel;
            private ComboBox cmbOperator;
            private Control _editor;   // значение
            private Control _editor2;  // второе значение (только Between)
            private TableLayoutPanel _root;
            private Form _form;
            private bool _rebuilding;

            public FilterCondition Result { get; private set; }

            private static readonly List<string> CommonOps = new List<string>
            {
                "Равно (Eq)", "Не равно (Ne)",
                "Содержит (Contains)", "Начинается с (StartsWith)", "Заканчивается на (EndsWith)",
                "Пустые (IsNull)", "Не пустые (IsNotNull)"
            };

            private static readonly List<string> CompareOps = new List<string>
            {
                "Равно (Eq)", "Не равно (Ne)",
                "Больше чем (Gt)", "Больше или равно (Ge)", "Меньше (Lt)", "Меньше или равно (Le)",
                "(Between) - диапазон",
                "Пустые (IsNull)", "Не пустые (IsNotNull)"
            };

            // Для guid/bool/enum сравнение на больше/меньше не имеет смысла
            private static readonly List<string> ReferenceOps = new List<string>
            {
                "Равно (Eq)", "Не равно (Ne)", "Пустые (IsNull)", "Не пустые (IsNotNull)"
            };

            // Элемент выпадающего списка в цепочке навигации
            private class PropItem
            {
                public IEdmProperty Property; // null = «остановиться на этом уровне»
                private readonly string _title;

                public PropItem(IEdmProperty property, string title)
                {
                    Property = property;
                    _title = title ?? (property != null ? property.Name : null);
                }

                public override string ToString() => _title;
            }

            public Фильтр(IEdmModel edm, IEdmProperty property)
            {
                _edm = edm;
                _property = property;

                _form = new Form
                {
                    Text = $"Фильтр: {property.Name}",
                    StartPosition = FormStartPosition.CenterScreen,
                    TopMost = true,
                    BackColor = Color.FromArgb(240, 240, 245),
                    FormBorderStyle = FormBorderStyle.FixedDialog,
                    MaximizeBox = false,
                    MinimizeBox = false
                };

                cmbOperator = new ComboBox
                {
                    DropDownStyle = ComboBoxStyle.DropDownList,
                    Dock = DockStyle.Fill,
                    Margin = new Padding(3),
                    Font = new Font("Segoe UI", 9F)
                };

                _pathPanel = new TableLayoutPanel
                {
                    Dock = DockStyle.Fill,
                    ColumnCount = 1,
                    AutoSize = true,
                    AutoSizeMode = AutoSizeMode.GrowAndShrink,
                    Margin = new Padding(0)
                };
                _pathPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

                _valuePanel = new TableLayoutPanel
                {
                    Dock = DockStyle.Fill,
                    ColumnCount = 1,
                    AutoSize = true,
                    AutoSizeMode = AutoSizeMode.GrowAndShrink,
                    Margin = new Padding(0)
                };
                _valuePanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

                var button = new Button
                {
                    Text = "OK",
                    AutoSize = true,
                    Margin = new Padding(8),
                    FlatStyle = FlatStyle.Flat,
                    BackColor = Color.FromArgb(100, 149, 237),
                    ForeColor = Color.White,
                    Cursor = Cursors.Hand
                };
                button.FlatAppearance.BorderSize = 0;
                button.Click += btnOk_Click;

                _root = new TableLayoutPanel
                {
                    Dock = DockStyle.Fill,
                    ColumnCount = 1,
                    Padding = new Padding(10),
                    AutoScroll = true
                };
                _root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
                for (int i = 0; i < 4; i++)
                    _root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
                _root.Controls.Add(cmbOperator, 0, 0);
                _root.Controls.Add(_pathPanel, 0, 1);
                _root.Controls.Add(_valuePanel, 0, 2);
                _root.Controls.Add(button, 0, 3);

                _form.Controls.Add(_root);

                // Начальная точка цепочки — сам реквизит колонки
                _path.Add(property);
                RebuildAll();

                cmbOperator.SelectedIndexChanged += (s, e) =>
                {
                    if (_rebuilding) return;
                    RebuildValueEditors();
                    _form.ClientSize = ПодогнатьРазмер(_root.GetPreferredSize(Size.Empty));
                };

                _form.ShowDialog();
                _form.Dispose();
                _form = null;
            }

            private void RebuildAll()
            {
                _rebuilding = true;
                RebuildPathPanel();
                FillOperators();
                RebuildValueEditors();
                _rebuilding = false;

                _form.Text = "Фильтр: " + string.Join(" / ", _path.Select(p => p.Name));
                _form.ClientSize = ПодогнатьРазмер(_root.GetPreferredSize(Size.Empty));
            }

            // Комбо появляется на каждом уровне, где тип — сущность (или коллекция сущностей)
            private void RebuildPathPanel()
            {
                _pathPanel.Controls.Clear();
                _pathPanel.RowStyles.Clear();

                for (int i = 0; i < _path.Count; i++)
                {
                    var target = Unwrap(_path[i].Type);
                    if (!(target.Definition is IEdmEntityType))
                        continue; // обычный реквизит — выбор не нужен

                    int level = i;
                    var cmb = new ComboBox
                    {
                        DropDownStyle = ComboBoxStyle.DropDownList,
                        Dock = DockStyle.Fill,
                        Margin = new Padding(3),
                        Font = new Font("Segoe UI", 9F)
                    };

                    // Первый пункт — «не опускаться ниже»: фильтруем саму сущность по её ключу Id
                    cmb.Items.Add(new PropItem(null, "(— фильтр по Id этой сущности)"));
                    foreach (var p in ((IEdmEntityType)target.Definition).Properties())
                        cmb.Items.Add(new PropItem(p, p.Name));

                    var current = i + 1 < _path.Count ? _path[i + 1] : null;
                    if (current != null)
                    {
                        foreach (PropItem item in cmb.Items)
                            if (item.Property == current) { cmb.SelectedItem = item; break; }
                    }
                    if (cmb.SelectedIndex < 0)
                        cmb.SelectedIndex = 0;

                    cmb.SelectedIndexChanged += (s, e) =>
                    {
                        if (_rebuilding) return;
                        var selected = cmb.SelectedItem as PropItem;
                        if (selected == null) return;

                        // Обрезаем всё, что глубже этого уровня, и опускаемся на шаг ниже (или остаёмся)
                        _path.RemoveRange(level + 1, _path.Count - (level + 1));
                        if (selected.Property != null)
                            _path.Add(selected.Property);
                        RebuildAll();
                    };

                    _pathPanel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
                    _pathPanel.Controls.Add(cmb, 0, _pathPanel.RowStyles.Count - 1);
                }
            }

            private void FillOperators()
            {
                cmbOperator.Items.Clear();

                var t = FinalValueType();
                bool stoppedAtCollection = _path[_path.Count - 1].Type.IsCollection();

                if (t.IsString())
                    foreach (var o in CommonOps) cmbOperator.Items.Add(o);
                else if (t.IsBoolean() || t.IsGuid() || t.IsEnum())
                    foreach (var o in ReferenceOps) cmbOperator.Items.Add(o);
                else if (t.IsInt16() || t.IsInt32() || t.IsInt64() || t.IsDecimal() || t.IsDouble() ||
                         t.IsDate() || t.IsDateTimeOffset())
                    foreach (var o in CompareOps) cmbOperator.Items.Add(o);
                else
                    foreach (var o in ReferenceOps) cmbOperator.Items.Add(o);

                // Остановились на самой коллекции — проверка на null не имеет смысла
                if (stoppedAtCollection)
                {
                    cmbOperator.Items.Remove("Пустые (IsNull)");
                    cmbOperator.Items.Remove("Не пустые (IsNotNull)");
                }

                if (cmbOperator.Items.Count > 0)
                    cmbOperator.SelectedIndex = 0;
            }

            private void RebuildValueEditors()
            {
                if (_editor != null) { _valuePanel.Controls.Remove(_editor); _editor.Dispose(); _editor = null; }
                if (_editor2 != null) { _valuePanel.Controls.Remove(_editor2); _editor2.Dispose(); _editor2 = null; }
                _valuePanel.RowStyles.Clear();

                var op = CurrentOp();
                if (op == FilterOp.IsNull || op == FilterOp.IsNotNull)
                    return; // значения не нужны

                var t = FinalValueType();

                _editor = CreateEditor(t);
                if (_editor != null)
                {
                    _editor.Dock = DockStyle.Fill;
                    _editor.Margin = new Padding(3);
                    _valuePanel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
                    _valuePanel.Controls.Add(_editor, 0, 0);
                }

                if (op == FilterOp.Between)
                {
                    _editor2 = CreateEditor(t);
                    if (_editor2 != null)
                    {
                        _editor2.Dock = DockStyle.Fill;
                        _editor2.Margin = new Padding(3);
                        _valuePanel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
                        _valuePanel.Controls.Add(_editor2, 0, 1);
                    }
                }
            }

            // Тип значения, по которому в итоге фильтруем:
            // обычный реквизит — его тип; сущность — Guid (ключ Id); коллекция — тип элемента
            private IEdmTypeReference FinalValueType()
            {
                var t = Unwrap(_path[_path.Count - 1].Type);
                if (t.Definition is IEdmEntityType)
                    return EdmCoreModel.Instance.GetInt64(true);
                return t;
            }

            private static IEdmTypeReference Unwrap(IEdmTypeReference t)
            {
                return t.IsCollection() ? t.AsCollection().ElementType() : t;
            }

            private FilterOp CurrentOp()
            {
                return РазобратьОператор(cmbOperator);
            }

            private void btnOk_Click(object sender, EventArgs e)
            {
                var op = CurrentOp();
                var t = FinalValueType();

                if (op == FilterOp.IsNull || op == FilterOp.IsNotNull)
                {
                    Result = MakeCondition(op, null, null);
                    CloseOk();
                    return;
                }

                var val1 = ReadValue(_editor);
                var val2 = op == FilterOp.Between ? ReadValue(_editor2) : null;

                if (val1 == null)
                {
                    MessageBox.Show("Укажите значение для фильтра!", "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
                if (op == FilterOp.Between && val2 == null)
                {
                    MessageBox.Show("Укажите вторую границу диапазона!", "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                if (t.IsGuid() && !Guid.TryParse(val1.ToString(), out _))
                {
                    MessageBox.Show("Значение должно быть идентификатором (GUID)!", "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                Result = MakeCondition(op, val1, val2);
                CloseOk();
            }

            private FilterCondition MakeCondition(FilterOp op, object v1, object v2)
            {
                var names = _path.Select(p => p.Name).ToList();

                // Если цепочка закончилась на сущности — фильтруем по её ключу Id
                if (Unwrap(_path[_path.Count - 1].Type).Definition is IEdmEntityType)
                    names.Add("Id");

                var colIndex = _path.FindIndex(p => p.Type.IsCollection());

                return new FilterCondition
                {
                    Path = names,
                    CollectionIndex = colIndex,   // -1 = обычный реквизит, без коллекции
                    Type = FinalValueType(),
                    Op = op,
                    Value = v1,
                    Value2 = v2
                };
            }

            private void CloseOk()
            {
                _form.DialogResult = DialogResult.OK;
                _form.Close();
            }

            private static FilterOp РазобратьОператор(ComboBox cmb)
            {
                string selected = cmb.SelectedItem.ToString();
                int start = selected.IndexOf('(');
                int end = selected.IndexOf(')');

                if (start != -1 && end != -1 && end > start)
                {
                    string code = selected.Substring(start + 1, end - start - 1);
                    if (Enum.TryParse(code, out FilterOp result))
                        return (FilterOp)result;
                }
                return FilterOp.Eq;
            }

            private Control CreateEditor(IEdmTypeReference t)
            {
                // Сущность сюда уже не попадает: она раскрывается в цепочку навигации,
                // а значение по ней — Guid

                if (t.IsString() || t.IsGuid())
                    return new TextBox { MinimumSize = new Size(380, 0) };

                if (t.IsInt16() || t.IsInt32() || t.IsInt64())
                    return new NumericUpDown { Minimum = decimal.MinValue, Maximum = decimal.MaxValue, MinimumSize = new Size(380, 0) };

                if (t.IsDecimal())
                    return new NumericUpDown { DecimalPlaces = 2, Minimum = decimal.MinValue, Maximum = decimal.MaxValue, MinimumSize = new Size(380, 0) };

                if (t.IsDate() || t.IsDateTimeOffset())
                    return new DateTimePicker { Format = DateTimePickerFormat.Short, MinimumSize = new Size(380, 0) };

                if (t.IsBoolean())
                {
                    var cb = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, MinimumSize = new Size(380, 0) };
                    cb.Items.AddRange(new object[] { "true", "false" });
                    cb.SelectedIndex = 0;
                    return cb;
                }

                if (t.IsEnum())
                {
                    var cb = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, MinimumSize = new Size(380, 0) };
                    foreach (var m in t.AsEnum().EnumDefinition().Members)
                        cb.Items.Add(m.Name);
                    if (cb.Items.Count > 0) cb.SelectedIndex = 0;
                    return cb;
                }

                return null;
            }

            private object ReadValue(Control c)
            {
                if (c is NumericUpDown) return ((NumericUpDown)c).Value;
                if (c is DateTimePicker) return ((DateTimePicker)c).Value;
                if (c is TextBox)
                {
                    var text = ((TextBox)c).Text;
                    return string.IsNullOrWhiteSpace(text) ? null : text;
                }
                if (c is ComboBox)
                {
                    var cb = (ComboBox)c;
                    // Исправлено: раньше было cb.Items.ToString() — это всегда служебное имя типа коллекции,
                    // поэтому булевы значения не распознавались
                    if (cb.Items.Count == 2 && cb.Items[0].ToString() == "true")
                        return bool.Parse(cb.SelectedItem.ToString());
                    return cb.SelectedItem;
                }
                return null;
            }

            public class FilterCondition
            {
                // Цепочка имён: { "Author" } — обычный реквизит; { "Author", "Name" } — реквизит сущности
                public List<string> Path { get; set; }
                // Индекс элемента Path, который является коллекцией; -1 — коллекции нет
                public int CollectionIndex { get; set; }
                public IEdmTypeReference Type { get; set; }
                public FilterOp Op { get; set; }
                public object Value { get; set; }
                public object Value2 { get; set; }
            }

            public enum FilterOp
            {
                Eq, Ne, Gt, Ge, Lt, Le, Between, Contains, StartsWith, EndsWith, IsNull, IsNotNull
            }
        }

        public static class ODataFilterBuilder
        {
            public static string Build(IReadOnlyList<Фильтр.FilterCondition> conditions)
            {
                var parts = new List<string>();
                foreach (var c in conditions)
                {
                    var s = BuildOne(c);
                    if (s != null) parts.Add(s);
                }
                return string.Join(" and ", parts);
            }

            public static string BuildOne(Фильтр.FilterCondition c)
            {
                if (c == null || c.Path == null || c.Path.Count == 0)
                    return null;

                // Коллекция: условие оборачивается в лямбду any()
                if (c.CollectionIndex >= 0)
                {
                    if (c.Op == Фильтр.FilterOp.IsNull || c.Op == Фильтр.FilterOp.IsNotNull)
                        return null;

                    string outer = string.Join("/", c.Path.Take(c.CollectionIndex + 1));
                    string innerPath = c.Path.Count > c.CollectionIndex + 1
                        ? "x/" + string.Join("/", c.Path.Skip(c.CollectionIndex + 1))
                        : "x";
                    string inner = Expr(innerPath, c.Type, c.Op, c.Value, c.Value2);

                    return inner == null ? null : outer + "/any(" + inner + ")";
                }

                string path = string.Join("/", c.Path);
                return Expr(path, c.Type, c.Op, c.Value, c.Value2);
            }

            private static string Expr(string path, IEdmTypeReference t, Фильтр.FilterOp op, object v, object v2)
            {
                if (op == Фильтр.FilterOp.IsNull) return path + " eq null";
                if (op == Фильтр.FilterOp.IsNotNull) return path + " ne null";
                if (v == null) return null;

                switch (op)
                {
                    case Фильтр.FilterOp.Between:
                        if (v2 == null) return null;
                        return string.Format("{0} ge {1} and {0} le {2}", path, Format(t, v), Format(t, v2));
                    case Фильтр.FilterOp.Contains:
                        return string.Format("contains({0}, {1})", path, Format(t, v));
                    case Фильтр.FilterOp.StartsWith:
                        return string.Format("startswith({0}, {1})", path, Format(t, v));
                    case Фильтр.FilterOp.EndsWith:
                        return string.Format("endswith({0}, {1})", path, Format(t, v));
                    default:
                        return string.Format("{0} {1} {2}", path, OpToStr(op), Format(t, v));
                }
            }

            static string OpToStr(Фильтр.FilterOp op)
            {
                switch (op)
                {
                    case Фильтр.FilterOp.Eq: return "eq";
                    case Фильтр.FilterOp.Ne: return "ne";
                    case Фильтр.FilterOp.Gt: return "gt";
                    case Фильтр.FilterOp.Ge: return "ge";
                    case Фильтр.FilterOp.Lt: return "lt";
                    case Фильтр.FilterOp.Le: return "le";
                    default: return "eq";
                }
            }

            static string Format(IEdmTypeReference t, object value)
            {
                if (value == null) return "null";

                if (t.IsString())
                    return "'" + value.ToString().Replace("'", "''") + "'";

                if (t.IsGuid())
                {
                    Guid g;
                    return Guid.TryParse(value.ToString(), out g)
                        ? "guid'" + g.ToString() + "'"
                        : "guid'" + value + "'";
                }

                if (t.IsBoolean())
                    return Convert.ToBoolean(value) ? "true" : "false";

                if (t.IsInt16() || t.IsInt32() || t.IsInt64())
                    return Convert.ToInt64(value).ToString(CultureInfo.InvariantCulture);

                if (t.IsDecimal())
                    return Convert.ToDecimal(value).ToString(CultureInfo.InvariantCulture);

                if (t.IsDouble() || t.IsSingle())
                    return Convert.ToDouble(value).ToString(CultureInfo.InvariantCulture);

                if (t.IsDateTimeOffset())
                {
                    var dto = value is DateTimeOffset
                        ? (DateTimeOffset)value
                        : new DateTimeOffset(Convert.ToDateTime(value));
                    return "datetimeoffset'" + dto.ToString("yyyy-MM-ddTHH:mm:sszzz", CultureInfo.InvariantCulture) + "'";
                }

                if (t.IsDate())
                    return "date'" + Convert.ToDateTime(value).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) + "'";

                if (t.IsEnum())
                    return t.FullName() + "'" + value + "'";

                return "'" + value.ToString().Replace("'", "''") + "'";
            }
        }

        /*
         * АРХИВ
         *

        public string ВыбратьСтарый(List<string> именаКнопок)
        {
            if (_form == null)
                return null;

            Кнопки кнопки = new Кнопки(именаКнопок);

            _form.ShowDialog();

            _результат = кнопки.НажатаяКнопка;
            _form.Dispose();
            return _результат;
        }

        public class Кнопки
        {
            public string НажатаяКнопка = "";

            public Кнопки(List<string> значения)
            {
                int maxLength = значения.Max(x => x.Length);
                int width = TextRenderer.MeasureText(значения.OrderByDescending(r => r.Length).FirstOrDefault(), new Font("Arial", 9)).Width;
                _form.Width = width + 35;
                int top = 30;
                foreach (var значение in значения)
                {
                    Button СамаКнопка = new Button() { Text = значение, Left = 10, Width = width, Top = top };
                    СамаКнопка.Click += (sender, e) => { НажатаяКнопка = значение; };
                    СамаКнопка.Click += (sender, e) => { _form.Close(); };
                    _form.Controls.Add(СамаКнопка);
                    top += 30;
                    _form.Height += 30;
                }
            }
        }

        public static string ЗапроситьВыбор(IEnumerable<string> names)
        {
            var тип = string.Empty;
            var maxLength = names.Max(s => s.Length);
            var реквизит = new ComboBox
            {
                Width = TextRenderer.MeasureText(names.OrderByDescending(r => r.Length).FirstOrDefault(), new Font("Arial", 9)).Width,
                Height = 80,
                Top = 5,
                Left = 5,
            };

            реквизит.Items.AddRange(names.ToArray());

            тип = Выбрать(реквизит, "Выбрать");

            return тип;
        }

         */
    }
}