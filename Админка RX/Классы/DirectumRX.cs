using Microsoft.OData.Edm;
using Simple.OData.Client;
using Simple.OData.Client.V4.Adapter.Extensions;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Админка_RX.Классы
{
    internal class DirectumRX
    {
        private static readonly Properties.Settings Параметры = Properties.Settings.Default;
        private static int MaxCount => Параметры.MaxCount;

        #region Клиент

        /// <summary>
        /// Клиент с параметрами из настроек приложения.
        /// </summary>
        public static ODataClient СоздатьКлиент()
        {
            return СоздатьКлиент(Параметры.Ссылка, Параметры.Логин, Параметры.Пароль);
        }

        /// <summary>
        /// Клиент с произвольными параметрами подключения.
        /// </summary>
        public static ODataClient СоздатьКлиент(string url, string login, string password)
        {
            var odataUrl = url.TrimEnd('/') + "/integration/odata/";
            var authenticationHeaderValue =
                Convert.ToBase64String(Encoding.UTF8.GetBytes($"{login}:{password}"));

            var settings = new ODataClientSettings(new Uri(odataUrl))
            {
                IgnoreUnmappedProperties = true
            };
            settings.BeforeRequest += message =>
                message.Headers.Add("Authorization", "Basic " + authenticationHeaderValue);

            // Для отладки:
            // settings.TraceFilter = ODataTrace.RequestContent | ODataTrace.ResponseContent;
            // settings.OnTrace = (format, args) => MessageBox.Show($"[OData] {string.Format(format, args)}");

            return new ODataClient(settings);
        }

        #endregion

        #region Получение

        /// <summary>
        /// Строка разворота для доп. реквизитов, либо null, если разворачивать нечего.
        /// </summary>
        private static string ПостроитьРазворот(string[] допРеквизиты)
        {
            if (допРеквизиты == null || допРеквизиты.Length == 0)
                return null;

            return $"$expand=*,{string.Join("($expand=*),", допРеквизиты)}($expand=*)";
        }

        /// <summary>
        /// Загрузка записей с пагинацией по $skip/$top, не более MaxCount записей.
        /// При ошибке возвращает null.
        /// </summary>
        public static async Task<IEnumerable<IDictionary<string, object>>> ПолучитьAsync(
            ODataClient oDataClient, string имя, string фильтр = null, string[] допРеквизиты = null)
        {
            const int размерСтраницы = 100;
            var результаты = new List<IDictionary<string, object>>();

            try
            {
                var разворот = ПостроитьРазворот(допРеквизиты);

                for (int пропустить = 0; пропустить < MaxCount; пропустить += размерСтраницы)
                {
                    var запрос = oDataClient.For(имя);
                    if (!string.IsNullOrEmpty(фильтр))
                        запрос = запрос.Filter(фильтр);
                    if (разворот != null)
                        запрос = запрос.QueryOptions(разворот);

                    var страница = await запрос
                        .Skip(пропустить)
                        .Top(размерСтраницы)
                        .FindEntriesAsync();

                    if (страница == null || !страница.Any())
                        break;

                    результаты.AddRange(страница);

                    if (страница.Count() < размерСтраницы)
                        break;
                }

                return результаты;
            }
            catch (WebRequestException ex)
            {
                MessageBox.Show($"Код: {ex.Code}\nОтвет сервера: {ex.Response}");
                return null;
            }
        }

        /// <summary>
        /// Загрузка одной записи по ИД.
        /// </summary>
        public static Task<IEnumerable<IDictionary<string, object>>> ПолучитьПоИДAsync(
            ODataClient oDataClient, string имя, string ид, string[] допРеквизиты = null)
        {
            return ПолучитьAsync(oDataClient, имя, $"Id eq {long.Parse(ид)}", допРеквизиты);
        }

        /// <summary>
        /// Только ИД всех записей сущности.
        /// </summary>
        public static async Task<IEnumerable<IDictionary<string, object>>> ПолучитьВсеИД(
            ODataClient oDataClient, string имя)
        {
            return await oDataClient.For(имя)
                .Select(new[] { "Id" })
                .FindEntriesAsync();
        }

        /// <summary>
        /// ИД последней созданной записи.
        /// </summary>
        public static async Task<IEnumerable<IDictionary<string, object>>> ПолучитьПоследнееИД(
            ODataClient oDataClient, string имя)
        {
            try
            {
                return await oDataClient.For(имя)
                    .Select(new[] { "Id" })
                    .OrderByDescending("Id")
                    .Top(1)
                    .FindEntriesAsync();
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message);
                return null;
            }
        }

        #endregion

        #region Изменение

        /// <summary>
        /// Обновление записи по ИД. Возвращает обновлённую запись либо null.
        /// </summary>
        public static async Task<IDictionary<string, object>> Изменить(
            ODataClient oDataClient, string имя, string ид,
            IDictionary<string, object> изменения, string[] допРеквизиты = null)
        {
            if (string.IsNullOrEmpty(ид))
                return null;

            try
            {
                var запрос = oDataClient.For(имя).Key(long.Parse(ид));

                var разворот = ПостроитьРазворот(допРеквизиты);
                if (разворот != null)
                    запрос = запрос.QueryOptions(разворот);

                return await запрос.Set(изменения).UpdateEntryAsync();
            }
            catch (WebRequestException ex)
            {
                MessageBox.Show($"Код: {ex.Code}\nОтвет сервера: {ex.Response}");
                return null;
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message);
                return null;
            }
        }

        public static async Task ИзменитьПакетно(
            ODataClient oDataClient, string имя, string ид,
            IDictionary<string, object> изменения,
            string[] допРеквизиты = null, IEdmModel edmModel = null)
        {
            if (string.IsNullOrEmpty(ид))
                return;

            try
            {
                long идЧисло = long.Parse(ид);
                var пакет = new ODataBatch(oDataClient);

                if (edmModel == null)
                {
                    var запрос = oDataClient.For(имя).Filter($"Id eq {идЧисло}");

                    if (допРеквизиты != null && допРеквизиты.Length > 0)
                        запрос = запрос.QueryOptions(ПостроитьРазворот(допРеквизиты));

                    запрос.Set(изменения);
                    пакет += async c => await запрос.UpdateEntryAsync();
                }
                else
                {
                    var набор = MetadataRX.ПолучитьНабор(edmModel, имя);
                    var типОбъекта = набор.EntityType();

                    long новыйИд = 0;

                    foreach (var изменение in изменения)
                    {
                        var свойство = типОбъекта.FindProperty(изменение.Key);
                        if (свойство == null)
                            continue;

                        var типРеквизита = MetadataRX.ПолучитьТипРеквизита(свойство);

                        if (типРеквизита != MetadataRX.ТипРеквизита.Коллекция)
                        {
                            var значение = new Dictionary<string, object>
                    {
                        { изменение.Key, изменение.Value }
                    };

                            if (типРеквизита == MetadataRX.ТипРеквизита.Сущность)
                                пакет += async c => await oDataClient.For(имя).Key(идЧисло)
                                    .Expand(изменение.Key)
                                    .Set(значение)
                                    .UpdateEntryAsync();
                            else
                                пакет += async c => await oDataClient.For(имя).Key(идЧисло)
                                    .Set(значение)
                                    .UpdateEntryAsync();

                            continue;
                        }

                        // Коллекция: записи с Id = -1 создаются, остальные изменяются.
                        if (!(изменение.Value is IDictionary<string, object>[] записи))
                            continue;

                        foreach (var запись in записи)
                        {
                            long ключЗаписи = -1;
                            if (запись.TryGetValue("Id", out var идЗначение) && идЗначение != null)
                                ключЗаписи = идЗначение.ToString() == "-1"
                                    ? --новыйИд
                                    : long.Parse(идЗначение.ToString());

                            if (ключЗаписи < 0)
                                пакет += async c => await oDataClient.For(имя).Key(идЧисло)
                                    .NavigateTo(изменение.Key)
                                    .Set(запись)
                                    .InsertEntryAsync();
                            else
                                пакет += async c => await oDataClient.For(имя).Key(идЧисло)
                                    .NavigateTo(изменение.Key).Key(ключЗаписи)
                                    .Set(запись)
                                    .UpdateEntryAsync();
                        }
                    }
                }

                await пакет.ExecuteAsync();
            }
            catch (WebRequestException ex)
            {
                MessageBox.Show($"Код: {ex.Code}\nОтвет сервера: {ex.Response}");
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message);
            }
        }

        #endregion

        #region Создание

        /// <summary>
        /// Создание записи: пустая запись с временным ИД -1, затем заполнение реквизитов.
        /// </summary>
        public static async Task Создать(
            ODataClient oDataClient, string имя, IDictionary<string, object> реквизиты)
        {
            var пакет = new ODataBatch(oDataClient);

            пакет += async c => await c.For(имя)
                .Set(new { Id = -1 })
                .InsertEntryAsync();

            пакет += async c => await c.For(имя).Key(-1)
                .Set(реквизиты)
                .UpdateEntryAsync();

            await пакет.ExecuteAsync();
        }

        #endregion

        #region Функции

        public static async Task<IDictionary<string, object>> IsCurrentUserAdmin(ODataClient oDataClient)
        {
            IDictionary<string, object> ответ = new Dictionary<string, object> { ["result"] = false };

            if (oDataClient == null)
                return ответ;

            try
            {
                ответ = await oDataClient.For("Company")
                    .Function("IsCurrentUserAdmin")
                    .ExecuteAsSingleAsync();
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message);
                ответ["result"] = false;
            }

            return ответ;
        }

        #endregion

        #region АРХИВ возможностей

        //public static async Task<IEnumerable<IDictionary<string, object>>> ПолучитьAsync(ODataClient oDataClient, string Имя, string ИД, string[] ДопРеквизиты)
        //{
        //    try
        //    {
        //        var query = oDataClient.For(Имя).Key(long.Parse(ИД));

        //        //query = query.QueryOptions(string.Join(",", реквизиты));
        //        query = query.QueryOptions($"$expand=*,{string.Join("($expand=*),", ДопРеквизиты)}($expand=*)");
        //        return await query.FindEntriesAsync();
        //    }
        //    catch
        //    {
        //        return null;
        //    }
        //}

        #endregion
    }
}