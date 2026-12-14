using Microsoft.OData.Edm;
using Simple.OData.Client;
using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Xml.Linq;
using Админка_RX.Классы;
using Мониторинг.Resources.Функции;
using static Админка_RX.Классы.MetadataRX;
using static Админка_RX.Классы.Функции;

namespace Админка_RX
{
    public partial class ChangePropertyForm : Form
    {
        public string Ид = string.Empty;
        public string Тип = string.Empty;
        public static ODataClient ODATAClient = MainForm.ODATAClient;
        public static IEdmModel EDMModel = MainForm.EDMModel;
        public List<IEdmProperty> ВсеРеквизиты = new List<IEdmProperty>();
        public List<IEdmNavigationProperty> НавигационныеРеквизиты = new List<IEdmNavigationProperty>();
        public List<string> ИменаНавигРеквиз = new List<string>();
        public IDictionary<string, object> Данные = new Dictionary<string, object>();
        public ТипЗапускаФормы ТипЗапускаФормы;
        private IEdmEntityType ТипОбъекта = null;
        private IEdmEntitySet ЭлементEdmМодели = null;

        public List<string> ТипыСущностей = MainForm.ТипыСущностей;

        private bool newOpen = true;

        public ChangePropertyForm()
        {
            InitializeComponent();
        }

        private void ChangePropertyForm_Load(object sender, EventArgs e)
        {
            if (Типы.Items.Count > 0)
            {
                if (string.IsNullOrEmpty(Типы.Text))
                    Типы.SelectedIndex = 0;
                var values = Типы.ComboBox.Items.Cast<object>().Select(i => i.ToString()).ToList();
                var f = TextRenderer.MeasureText(values.OrderByDescending(r => r.Length).FirstOrDefault(), new Font("Segoe UI", 9)).Width;
                Типы.DropDownWidth = f;   // фиксированная ширина элемента на панели
                Типы.Width = f;
            }
        }

        public async void ЗаполнитьТаблицу()
        {
            try
            {
                var contextMenu = new ContextMenuStrip();
                contextMenu.Items.Add("Изменить значение ячейки");
                contextMenu.ItemClicked += ContextMenu_ItemClicked;

                ЭлементEdmМодели = ПолучитьНабор(EDMModel, Тип);
                ТипОбъекта = ЭлементEdmМодели.EntityType();
                ВсеРеквизиты = ТипОбъекта.Properties().ToList();
                НавигационныеРеквизиты = ТипОбъекта.NavigationProperties().ToList();
                ИменаНавигРеквиз = НавигационныеРеквизиты.Select(i => i.Name).ToList();

                var фильтр = $"Id eq {long.Parse(Ид)}";

                // Создадим колонки
                СоздатьКолонки();

                // ПолучитьAsync сам не добавляет $expand, если массив пуст
                var записи = await DirectumRX.ПолучитьAsync(ODATAClient, Тип, фильтр, ИменаНавигРеквиз.ToArray());
                if (записи == null || !записи.Any())
                    return;

                Данные = записи.First();

                foreach (var line in Данные.ToList())
                {
                    var name = line.Key;
                    var value = line.Value;

                    var property = ВсеРеквизиты.FirstOrDefault(r => r.Name == name);
                    if (property == null)
                        continue;

                    var типРеквизита = ПолучитьТипРеквизита(property);

                    if (типРеквизита == ТипРеквизита.Обычный)
                    {
                        if (property.IsKey())
                            continue;

                        var имяТипа = ПолучитьИмяТипаРеквизита(property);
                        Функции.ДобавитьСтроку(Таблица, имяТипа, имяТипа, name, value, Тип);
                    }

                    if (типРеквизита == ТипРеквизита.Сущность || типРеквизита == ТипРеквизита.Коллекция)
                    {
                        var navProperty = (IEdmNavigationProperty)property;
                        var имяТипа = navProperty.ToEntityType().Name;
                        var типСущ = ЭлементEdmМодели.FindNavigationTarget(navProperty);
                        var значение = типРеквизита == ТипРеквизита.Сущность
                            ? ((IDictionary<string, object>)value)?["Id"]
                            : "[Просмотр при изменении значений]";

                        Функции.ДобавитьСтроку(Таблица, имяТипа, типСущ.Name, name, значение, Тип);
                    }
                }

                Таблица.Columns[4].ContextMenuStrip = contextMenu;
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message);
            }

            newOpen = false;
        }

        private void ИзменитьЗначение()
        {
            var f = Таблица.SelectedCells;
            var rowsInd = new List<int>();

            foreach (DataGridViewCell cell in f)
            {
                int rowInd = cell.RowIndex;
                // Чтобы не повторялась строка, а то если выделили много — повторяет
                if (rowsInd.Contains(rowInd))
                    continue;

                rowsInd.Add(rowInd);
                ИзменитьЗначениеРеквизита(rowInd);
            }
        }

        public void ИзменитьЗначениеРеквизита(int rowInd)
        {
            try
            {
                var типСущ = Таблица.Rows[rowInd].Cells[1].Value;  // Тип
                var имяРекв = Таблица.Rows[rowInd].Cells[2].Value; // Имя реквизита
                var значение = Таблица.Rows[rowInd].Cells[4].Value;

                var property = ТипОбъекта.FindProperty(имяРекв.ToString());
                var типРеквизита = ПолучитьТипРеквизита(property);

                if (типРеквизита == ТипРеквизита.Обычный)
                {
                    ТипВвода типВвода = ТипВвода.Все;
                    // Сменим тип ввода
                    ОпределитьТипВвода(типСущ.ToString(), ref типВвода);

                    Диалоги.Выбрать("Выбор", типВвода, значение, Таблица.Rows[rowInd].Cells[4]);
                    return;
                }

                if (типРеквизита == ТипРеквизита.Сущность)
                {
                    using (SelectForm selForm = new SelectForm())
                    {
                        selForm.ТипСущности.Text = типСущ.ToString();
                        selForm.Тип = типСущ.ToString();
                        selForm.ИДЗаписи.Text = Ид;
                        selForm.Ид = Ид;
                        selForm.Cell = Таблица.Rows[rowInd].Cells[4];
                        selForm.ShowDialog();
                    }

                    return;
                }

                if (типРеквизита == ТипРеквизита.Коллекция)
                {
                    using (DopChangeForm changeForm = new DopChangeForm())
                    {
                        changeForm.ТипСущности.Text = типСущ.ToString();
                        changeForm.Тип = типСущ.ToString();
                        changeForm.ОсновнойТип = Тип;
                        changeForm.ИДЗаписи.Text = Ид;
                        changeForm.Ид = Ид;
                        changeForm.ИмяРеквизита = имяРекв.ToString();
                        changeForm.Text += " " + имяРекв.ToString();

                        changeForm.ShowDialog();
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message);
            }
        }

        private void СоздатьКолонки()
        {
            СоздатьКолонку(Таблица, new DataGridViewTextBoxColumn(), "ТипРеквизита", "Тип реквизита", DataGridViewAutoSizeColumnMode.AllCells, false, false);
            СоздатьКолонку(Таблица, new DataGridViewTextBoxColumn(), "Тип", "Тип", DataGridViewAutoSizeColumnMode.AllCells, true, false);
            СоздатьКолонку(Таблица, new DataGridViewTextBoxColumn(), "ИмяРекв", "Имя реквизита", DataGridViewAutoSizeColumnMode.AllCells, true, false);
            СоздатьКолонку(Таблица, new DataGridViewTextBoxColumn(), "РусИмяРекв", "Русское имя реквизита", DataGridViewAutoSizeColumnMode.AllCells, true, false);
            СоздатьКолонку(Таблица, new DataGridViewTextBoxColumn(), "Значение", "Значение", DataGridViewAutoSizeColumnMode.Fill, true, false);
        }

        private async void Изменить_Click(object sender, EventArgs e)
        {
            // Результат Проверить сейчас не передаётся — обновляется весь Данные, как и раньше.
            await Проверить(ODATAClient, EDMModel, ТипыСущностей, Тип, Ид, ИменаНавигРеквиз.ToArray(), Данные);

            try
            {
                await DirectumRX.ИзменитьПакетно(ODATAClient, /*EDMModel,*/ Тип, Ид, Данные, ИменаНавигРеквиз.ToArray());
                this.Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message);
            }
        }

        private void ContextMenu_ItemClicked(object sender, ToolStripItemClickedEventArgs e)
        {
            ИзменитьЗначение();
        }

        private void Таблица_MouseDown(object sender, MouseEventArgs e)
        {
            // Выделение ячейки после нажатия ПКМ
            if (e.Button == MouseButtons.Right)
            {
                var f = Таблица.HitTest(e.X, e.Y);
                Таблица.CurrentCell = Таблица[f.ColumnIndex, f.RowIndex];
            }
        }

        private async void Таблица_CellValueChanged(object sender, DataGridViewCellEventArgs e)
        {
            // Только если изменяется колонка со значением
            if (e.ColumnIndex != 4 || newOpen)
                return;

            try
            {
                var типСущ = Таблица.Rows[e.RowIndex].Cells[1].Value;
                var имяРекв = Таблица.Rows[e.RowIndex].Cells[2].Value;
                var значение = Таблица.Rows[e.RowIndex].Cells[4].Value;
                var name = имяРекв.ToString();

                var property = ТипОбъекта.FindProperty(name);
                var типРеквизита = ПолучитьТипРеквизита(property);

                if (типРеквизита == ТипРеквизита.Обычный)
                {
                    ЗаменитьДанные(name, значение);
                    return;
                }

                if (типРеквизита == ТипРеквизита.Сущность)
                {
                    if (значение == null)
                    {
                        ЗаменитьДанные(name, null);
                        return;
                    }

                    var фильтр = $"Id eq {long.Parse(значение.ToString())}";

                    var значениеРХ = await DirectumRX.ПолучитьAsync(ODATAClient, типСущ.ToString(), фильтр);
                    if (значениеРХ != null && значениеРХ.Any())
                    {
                        ЗаменитьДанные(name, значениеРХ.First());
                        return;
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message);
            }
        }

        /// <summary>Замена значения в Данные: индексатор и добавляет, и перезаписывает.</summary>
        private void ЗаменитьДанные(string name, object значение)
        {
            Данные[name] = значение;
        }

        private void Типы_TextChanged(object sender, EventArgs e)
        {
            var rec = (ToolStripComboBox)sender;

            if (string.IsNullOrEmpty(rec.Text))
                return;

            Таблица.DataSource = null;
            Таблица.Rows.Clear();
            Таблица.Columns.Clear();
            Таблица.Refresh();
            this.Refresh();

            Тип = rec.Text;

            ВсеРеквизиты = new List<IEdmProperty>();
            НавигационныеРеквизиты = new List<IEdmNavigationProperty>();
            ИменаНавигРеквиз = new List<string>();
            ТипОбъекта = null;
            ЭлементEdmМодели = null;

            ЗаполнитьТаблицу();
        }

        #region Проверка

        public async Task<IDictionary<string, object>> Проверить(ODataClient oDataClient, IEdmModel edmModel, List<string> типыСущностей, string Имя, string ИД, string[] ДопРеквизиты, IDictionary<string, object> Изменения)
        {
            if (string.IsNullOrEmpty(ИД))
                return null;

            var изменения = new Dictionary<string, object>();

            // Перепроверим все реквизиты на сходство. Изменяем только если значения не равны.
            var фильтр = $"Id eq {long.Parse(ИД)}";
            var данные = await DirectumRX.ПолучитьAsync(oDataClient, Имя, фильтр, ДопРеквизиты);
            if (данные == null || !данные.Any())
                return изменения;

            var запись = данные.First();

            foreach (var item in Изменения)
            {
                var property = ТипОбъекта.FindProperty(item.Key);
                if (property == null)
                    continue;

                var типРеквизита = ПолучитьТипРеквизита(property);
                var староеЗначение = запись.ContainsKey(item.Key) ? запись[item.Key] : null;

                if (типРеквизита == ТипРеквизита.Коллекция)
                {
                    var изменённаяКоллекция = СравнитьКоллекцию(edmModel, item.Key, item.Value, староеЗначение);
                    if (изменённаяКоллекция != null)
                        изменения[item.Key] = изменённаяКоллекция;

                    continue;
                }

                if (типРеквизита == ТипРеквизита.Сущность)
                {
                    if (ОтличаютсяПоИд(староеЗначение, item.Value))
                        изменения[item.Key] = item.Value;

                    continue;
                }

                // Обычный
                if (Отличаются(староеЗначение, item.Value))
                    изменения[item.Key] = item.Value;
            }

            return изменения;
        }

        /// <summary>
        /// Сравнение обычных значений с учётом null: считаются разными,
        /// если один null, а другой нет, либо строковые представления расходятся.
        /// </summary>
        private static bool Отличаются(object староеЗначение, object значение)
        {
            if (староеЗначение == null && значение == null)
                return false;
            if (староеЗначение == null || значение == null)
                return true;

            return староеЗначение.ToString() != значение.ToString();
        }

        /// <summary>
        /// Сравнение значений-сущностей по Id.
        /// </summary>
        private static bool ОтличаютсяПоИд(object староеЗначение, object значение)
        {
            if (староеЗначение == null && значение == null)
                return false;
            if (староеЗначение == null || значение == null)
                return true;

            var id = ((IDictionary<string, object>)значение)["Id"];
            var idOld = ((IDictionary<string, object>)староеЗначение)["Id"];

            return !idOld.Equals(id);
        }

        /// <summary>
        /// Сравнение новой коллекции со старой.
        /// Строки с Id = -1 пишутся целиком (кроме MemoIT),
        /// существующие — только изменённые реквизиты с добавленным Id строки.
        /// Возвращает массив изменений либо null, если их нет.
        /// </summary>
        private IDictionary<string, object>[] СравнитьКоллекцию(IEdmModel edmModel, string имя, object новоеЗначение, object староеЗначение)
        {
            var свойство = ТипОбъекта.FindProperty(имя) as IEdmNavigationProperty;
            var типСущ = ЭлементEdmМодели.FindNavigationTarget(свойство);
            var типОбъектаКоллекции = ПолучитьНабор(edmModel, типСущ.Name).EntityType();
            var навигационныеИмена = типОбъектаКоллекции.NavigationProperties().Select(n => n.Name).ToList();

            if (!(новоеЗначение is IDictionary<string, object>[] новые))
                return null;

            var старые = староеЗначение as IDictionary<string, object>[];
            var результат = new List<IDictionary<string, object>>();

            foreach (var строка in новые)
            {
                if (!строка.ContainsKey("Id"))
                    continue;

                long идСтроки = long.Parse(строка["Id"].ToString());

                if (идСтроки == -1)
                {
                    // Новая строка коллекции — пишем целиком
                    var новая = new Dictionary<string, object>();
                    foreach (var it in строка)
                    {
                        if (it.Key != "MemoIT")
                            новая[it.Key] = it.Value;
                    }

                    if (новая.Any())
                        результат.Add(новая);

                    continue;
                }

                // Существующая строка: добавляем только изменённые реквизиты
                var старая = старые != null
                    ? старые.FirstOrDefault(i => i.ContainsKey("Id") && i["Id"].Equals(идСтроки))
                    : null;

                if (старая == null)
                    continue;

                var изменённая = new Dictionary<string, object>();
                bool естьИзменения = false;

                foreach (var it in строка)
                {
                    if (!старая.ContainsKey(it.Key))
                        continue; // в старых данных реквизита нет — сравнить не с чем

                    var отличается = навигационныеИмена.Contains(it.Key)
                        ? ОтличаютсяПоИд(старая[it.Key], it.Value)
                        : Отличаются(старая[it.Key], it.Value);

                    if (отличается)
                    {
                        изменённая[it.Key] = it.Value;
                        естьИзменения = true;
                    }
                }

                if (естьИзменения)
                {
                    изменённая["Id"] = идСтроки;
                    результат.Add(изменённая);
                }
            }

            return результат.Any() ? результат.ToArray() : null;
        }

        #endregion
    }
}