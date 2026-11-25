using Microsoft.OData.Edm;
using Microsoft.OData.Edm.Csdl;
using Microsoft.OData.Edm.Vocabularies;
using Simple.OData.Client;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Runtime.InteropServices;
using System.Security.AccessControl;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Xml;
using System.Xml.Linq;
using static System.Net.WebRequestMethods;


namespace Админка_RX.Классы
{

    public class MetadataRX
    {
        private static Properties.Settings Параметры = Properties.Settings.Default;

        private static string Url = Параметры.Ссылка;
        // URL сервиса интеграции
        private static string OdataUrl = Url + "/integration/odata/";
        private static string MetadataUrl = Url + "/integration/odata/$metadata";

        // Логин для Basic-аутентификации.
        private static string Login = Параметры.Логин;

        // Пароль для Basic-аутентификации.
        private static string Password = Параметры.Пароль;





        public static XmlDocument ПолучитьМетаданные()
        {
            // Create a request for the URL. 
            WebRequest request = WebRequest.Create(MetadataUrl);

            //set the credentials.
            request.Credentials = CredentialCache.DefaultCredentials;

            var authenticationHeaderValue = Convert.ToBase64String(Encoding.UTF8.GetBytes($"{Login}:{Password}"));
            request.Headers.Add("Authorization", "Basic " + authenticationHeaderValue);

            // Get the response.
            WebResponse response = request.GetResponse();

            // Get the stream containing content returned by the server.
            Stream dataStream = response.GetResponseStream();

            // Open the stream using a StreamReader for easy access.
            StreamReader reader = new StreamReader(dataStream);

            // Read the content.
            string responseFromServer = reader.ReadToEnd();

            XmlDocument xmlDoc = new XmlDocument();
            xmlDoc.Load(new StringReader(responseFromServer));
            xmlDoc.Save(@"C:\Новая папка (2)\ff.xml");
            // Clean up the streams and the response.
            reader.Close();
            response.Close();

            return xmlDoc;
        }

        public static Stream ПолучитьМетаданныеStream()
        {

            try
            {
                HttpWebRequest request = (HttpWebRequest)WebRequest.Create(MetadataUrl);

                //set the credentials.
                request.Credentials = CredentialCache.DefaultCredentials;

                var authenticationHeaderValue = Convert.ToBase64String(Encoding.UTF8.GetBytes($"{Login}:{Password}"));
                request.Headers.Add("Authorization", "Basic " + authenticationHeaderValue);

                // Настройка запроса...
                HttpWebResponse response = (HttpWebResponse)request.GetResponse();
                // Обработка ответа
                return response.GetResponseStream();
            }
            catch (WebException ex)
            {
                // Здесь можно проанализировать ex.Response, чтобы понять природу ошибки
                if (ex.Response is HttpWebResponse httpResponse)
                {
                    HttpStatusCode statusCode = httpResponse.StatusCode;
                    // Логируем или обрабатываем разные коды статусов
                    MessageBox.Show($"Ошибка с кодом: {statusCode}");
                }
                // Также можно получить сообщение об ошибке
                MessageBox.Show($"Сообщение: {ex.Message}");
            }

            //// Create a request for the URL. 
            //WebRequest request = WebRequest.Create(MetadataUrl);

            ////set the credentials.
            //request.Credentials = CredentialCache.DefaultCredentials;

            //var authenticationHeaderValue = Convert.ToBase64String(Encoding.UTF8.GetBytes($"{Login}:{Password}"));
            //request.Headers.Add("Authorization", "Basic " + authenticationHeaderValue);

            //// Get the response.
            //WebResponse response = request.GetResponse();

            //// Get the stream containing content returned by the server.
            //return response.GetResponseStream();

            return null;
        }


        public static IEdmModel ПолучитьEdmМодель()
        {
            IEdmModel edmModel = null;
            using (Stream ss = MetadataRX.ПолучитьМетаданныеStream())
            {
                if (ss == null)
                    return null;
                XmlTextReader reader = new XmlTextReader(ss);

                edmModel = CsdlReader.Parse(reader);
            }

            return edmModel;
        }

        public static IEdmModel ПолучитьEdmМодель(string url, string login, string password)
        {
            Url = url;
            MetadataUrl = Url + "/integration/odata/$metadata";
            Login = login;
            Password = password;

            return ПолучитьEdmМодель();
        }

        public static List<string> ПолучитьТипыСущностей(IEdmModel edm)
        {

            //var elements = edm.EntityContainer.Elements;
            var elements = edm.EntityContainer.EntitySets();
            var значения = new List<string>();

            elements = elements.OrderBy(e => e.Name);
            foreach (IEdmEntitySet elem in elements)
            {
                var структТип = MetadataRX.ПолучитьСтруктурированныйТип(elem);

                var baseType2 = структТип as IEdmEntityType; // entity name

                var baseType = структТип.BaseType; // entity name

                var propertys = ПолучитьВсеРеквизитыТипа(структТип, new List<IEdmProperty>());

                // Если нет реквиитов или только ИД, то пропускаем вообще
                if (!propertys.Any())
                    continue;
                else if (propertys.Count() == 1 && propertys.First().Name == "Id")
                    continue;
                else if (propertys.Count() == 1)
                    continue;

                if (!НужныйТипСущности(baseType2))
                    continue;

                var schemaType = baseType2 as IEdmSchemaType;

                значения.Add(elem.Name);

                //if (baseType != null && DirectumRX.НужныйТипСущности(baseType))
                //    значения.Add(elem.Name);
                //else if (baseType == null)
                //    значения.Add(elem.Name);

            }

            return значения;
        }

        public static IEdmEntitySet ПолучитьНабор(IEdmModel edm, string имя)
        {

            try
            {
                var f = edm.FindDeclaredEntitySet(имя);
                return f;
            }
            catch (System.StackOverflowException)
            { return null; }

        }

        public static IEdmEntitySet ПолучитьНабор(IEdmModel model, IEdmEntityType entityType)
        {
            IEdmEntitySet entitySet = null;
            // Проходим по всем контейнерам в модели
            foreach (var container in model.SchemaElements.OfType<IEdmEntityContainer>())
            {
                entitySet = container.EntitySets().FirstOrDefault(s => s.EntityType() == entityType);
                if (entitySet != null)
                    continue;
            }

            return entitySet;
        }


        public static IEdmEntitySet ПолучитьРеквизитыТипаРеквизита(IEdmModel edm, string имя)
        {
            var elements = edm.EntityContainer.Elements;

            foreach (IEdmEntitySet entity in elements)
            {
                string entityName = entity.Name; // entity name

                IEdmCollectionType edmCollectionType = (IEdmCollectionType)entity.Type;
                IEdmType edmType = edmCollectionType.ElementType.Definition;

                IEdmEntityType edmStructuredType = edmType as IEdmEntityType;
                if (имя == edmStructuredType.Name)
                    return entity;

            }





            //elements.Where(e => e.);

            return null;
        }

        public static List<string> ПолучитьИменаНаследников(IEdmModel edm, string тип)
        {

            var элементEdmМодели = MetadataRX.ПолучитьНабор(edm, тип);
            var структурныйТип = MetadataRX.ПолучитьСтруктурированныйТип(элементEdmМодели);

            var значения = new List<string>();

            IEdmEntityType baseType = структурныйТип as IEdmEntityType;
            // 10 наследников
            int i = 10;

            for (int j = 1; j != i && baseType != null; j++)
            {
                var type = baseType;

                var name = type.Name;
                var едмМодель = MetadataRX.ПолучитьРеквизитыТипаРеквизита(edm, name);
                if (едмМодель.Name != тип)
                    значения.Add(едмМодель.Name);

                if (baseType == type)
                    baseType = baseType.BaseType as IEdmEntityType;

            }





            return значения;
        }

        public static List<string> ПолучитьИменаНаследников(IEdmModel edm, string основнойТип, string тип, List<string> list, IDictionary<string, string> типИТипыСущности)
        {
            if (string.IsNullOrEmpty(тип))
                return list;

            var элементEdmМодели = MetadataRX.ПолучитьНабор(edm, тип);
            var структурныйТип = MetadataRX.ПолучитьСтруктурированныйТип(элементEdmМодели);


            IEdmEntityType baseType = структурныйТип as IEdmEntityType;


            var type = baseType.Name;
            string name = string.Empty;
            типИТипыСущности.TryGetValue(type, out name);

            if (основнойТип != name)
                list.Add(name);


            if (baseType.BaseType != null)
            {
                name = string.Empty;
                типИТипыСущности.TryGetValue(((IEdmEntityType)baseType.BaseType).Name, out name);
                return ПолучитьИменаНаследников(edm, основнойТип, name, list, типИТипыСущности);
            }
            else
                return list;
        }


        public static IDictionary<string, string> ПолучитьТипыИТипыСущности(IEdmModel edm, List<string> типыСущностей)
        {
            IDictionary<string, string> типыСущностиИТип = new Dictionary<string, string>();

            foreach (var тип in типыСущностей)
            {
                var элементEdmМодели = MetadataRX.ПолучитьНабор(edm, тип);
                if (элементEdmМодели != null)
                {
                    var структурныйТип = MetadataRX.ПолучитьСтруктурированныйТип(элементEdmМодели);
                    IEdmEntityType baseType = структурныйТип as IEdmEntityType;
                    if (!типыСущностиИТип.ContainsKey(baseType.Name))
                        типыСущностиИТип.Add(baseType.Name, тип);

                }
            }

            return типыСущностиИТип;
        }


        public static IEdmStructuredType ПолучитьСтруктурированныйТип(IEdmEntitySet entity)
        {
            var entityType = entity.EntityType(); // entity name

            return entityType;
        }



        public static bool БазовыйТип(string тип)
        {
            //String
            //Boolean
            //DateTimeOffset
            //Int32
            //Int64
            //Double
            switch (тип)
            {
                case "String":
                    return true;
                case "Boolean":
                    return true;
                case "DateTimeOffset":
                    return true;
                case "Int32":
                    return true;
                case "Int64":
                    return true;
                case "Double":
                    return true;
                case "Guid":
                    return true;
                case "DateTime": // Д5
                    return true;

                default:
                    return false;
            }
        }


        public enum ТипВвода
        {
            String,
            Boolean,
            DateTimeOffset,
            Int32,
            Int64,
            Double,
            Guid,
            Все
        }

        public static void ОпределитьТипВвода(string типОбычногоРеквизита, ref ТипВвода типВвода)
        {
            типВвода = ТипВвода.Все;

            switch (типОбычногоРеквизита)
            {
                case "String":
                    типВвода = ТипВвода.String;
                    break;

                case "Boolean":
                    типВвода = ТипВвода.Boolean;
                    break;

                case "DateTimeOffset":
                    типВвода = ТипВвода.DateTimeOffset;
                    break;

                case "Int32":
                    типВвода = ТипВвода.Int32;
                    break;

                case "Int64":
                    типВвода = ТипВвода.Int64;
                    break;

                case "Double":
                    типВвода = ТипВвода.Double;
                    break;

                case "Guid":
                    типВвода = ТипВвода.Guid;
                    break;


                default:

                    break;

            }
        }

        public static string ПолучитьИмяТипаРеквизита(IEdmProperty property)
        {
            if (property.PropertyKind == EdmPropertyKind.Navigation)
                return ((IEdmEntityType)property.Type.Definition).Name;
            if (property.PropertyKind == EdmPropertyKind.Structural)
                return ((IEdmPrimitiveType)property.Type.Definition).Name;


            return ((IEdmEntityType)property.Type.Definition).Name;
        }



        public static IDictionary<string, object> ПолучитьВсеРеквизитыТипа(IEdmStructuredType edmType, IDictionary<string, object> лист)
        {
            IEdmEntityType baseType = (IEdmEntityType)edmType;

            var name = baseType.Name;



            foreach (IEdmProperty property in edmType.DeclaredProperties)
            {

                // Имя реквизита
                string propertyName = property.Name;

                IEdmType edmType2 = property.Type.Definition;
                string elementName = ПолучитьИмяТипаРеквизита(property);

                var типРеквизита = ПолучитьТипРеквизита(property);

                if (типРеквизита == ТипРеквизита.Обычный)
                    if (!лист.ContainsKey(propertyName))
                        лист.Add(propertyName, elementName);


                if (типРеквизита == ТипРеквизита.Сущность)
                    if (!лист.ContainsKey(propertyName))
                        лист.Add(propertyName, elementName);


                if (типРеквизита == ТипРеквизита.Коллекция)
                    if (!лист.ContainsKey(propertyName))
                        лист.Add(propertyName, elementName);


            }


            if (edmType.BaseType != null)
                return ПолучитьВсеРеквизитыТипа(edmType.BaseType, лист);
            else
                return лист;
        }

        public static List<IEdmProperty> ПолучитьВсеРеквизитыТипа(IEdmStructuredType edmType, List<IEdmProperty> лист)
        {
            IEdmEntityType baseType = (IEdmEntityType)edmType;

            var name = baseType.Name;



            foreach (IEdmProperty property in edmType.DeclaredProperties)
                лист.Add(property);


            if (edmType.BaseType != null)
                return ПолучитьВсеРеквизитыТипа(edmType.BaseType, лист);
            else
                return лист;
        }

        public static ТипРеквизита? ПолучитьТипРеквизита(IEdmProperty property)
        {
            if (property == null)
                return null;
            // Имя реквизита
            string propertyName = property.Name;

            IEdmType type = property.Type.Definition;

            if (type.TypeKind == EdmTypeKind.Primitive)
                return ТипРеквизита.Обычный;

            if (type.TypeKind == EdmTypeKind.Entity)
                return ТипРеквизита.Сущность;

            if (type.TypeKind == EdmTypeKind.Collection)
                return ТипРеквизита.Коллекция;

            return null;

        }


        public enum ТипРеквизита
        {
            Обычный,
            Сущность,
            Коллекция
        }

        public static bool НужныйТипСущности(IEdmEntityType тип)
        {
            IEdmStructuredType baseType = тип;
            // 10 наследников

            int i = 10;
            bool ok = true;

            for (int j = 1; j != i && baseType != null; j++)
            {
                var type = baseType;
                var ss = baseType as IEdmEntityType;
                var nameFull = ss.FullName();
                if (nameFull.Contains("Sungero.IntegrationService.Models.Generated.Workflow") || // Задачи и задания

                    nameFull.Contains("IOfficialDocumentTrackingDto") ||
                    nameFull.Contains("IElectronicDocumentVersionsDto") || // Версии документа (есть примеры как добавлять, не тут уж точно)
                    nameFull.Contains("IGroupRecipientLinksDto")
                    )
                {
                    ok = false;
                    break;
                }

                if (baseType == type)
                    baseType = baseType.BaseType;
            }

            return ok;
        }


        public static async Task<IDictionary<string, object>> Поиск(ODataClient oDataClient, IEdmModel edmModel, string Имя, string[] ДопРеквизиты, List<string> РеквизитыСравнения)
        {
            IDictionary<string, object> изменения = new Dictionary<string, object>();

            var элементEdmМодели = MetadataRX.ПолучитьНабор(edmModel, Имя);

            var структурныйТип = MetadataRX.ПолучитьСтруктурированныйТип(элементEdmМодели);
            // Получим все имена и типы реквизитов типа сущности для дальнейшего сравнения 
            var типОбъекта = элементEdmМодели.EntityType();
            var nameType = типОбъекта.Name;

            IDictionary<string, object> всеРеквизиты = new Dictionary<string, object>();
            var реквизиты = MetadataRX.ПолучитьВсеРеквизитыТипа(структурныйТип, всеРеквизиты);

            return изменения;
        }


        public static string РусскоеИмяРеквизита(IEdmModel edm, string имяРеквизита, string типРеквизита, string типСущности)
        {
            string имя = string.Empty;
            var Файлы = Параметры.Файлы;

            var типы = MetadataRX.ПолучитьИменаНаследников(edm, типСущности);


            foreach (var тип in типы)
            {
                var элементEdmМодели = MetadataRX.ПолучитьНабор(edm, тип);

                var структурныйТип = MetadataRX.ПолучитьСтруктурированныйТип(элементEdmМодели);

                var типОбъекта = элементEdmМодели.EntityType();

                var name = типОбъекта.Name;
                if (Файлы.Tables.Contains(name))
                {
                    var tab = Файлы.Tables[name];
                    // Обычный
                    if (tab.Columns.Contains("Property_" + имяРеквизита))
                    {
                        var ind = tab.Columns.IndexOf("Property_" + имяРеквизита);
                        имя = tab.Rows[0][ind].ToString();
                    }

                    // Enum 
                    //if (tab.Columns.Contains("Enum_" + имяРеквизита))
                    //{
                    //    var ind = tab.Columns.IndexOf("Enum_" + имяРеквизита);
                    //    имя =
                    //}
                }
            }

            return имя;
        }


        public static string ПолучитьИмяТипаСущности(string типСущности)
        {
            string имяТипаСущности = string.Empty;

            if (типСущности.StartsWith("I") && типСущности.EndsWith("Dto"))
                имяТипаСущности = типСущности.Substring(1, типСущности.Length - 4);

            return имяТипаСущности;
        }


        public static string ПолучитьСтрокуФильтра(MetadataRX.ТипВвода типВвода, string name, object val)
        {
            string filter = string.Empty;
            // Число
            if (типВвода == MetadataRX.ТипВвода.Int32 || типВвода == MetadataRX.ТипВвода.Int64 || типВвода == MetadataRX.ТипВвода.Double)
                filter = string.Format("{0} eq {1}", name, val);
            // Гуид
            if (типВвода == MetadataRX.ТипВвода.Guid)
                filter = string.Format("{0} eq guid'{1}'", name, val);
            //Строка
            if (типВвода == MetadataRX.ТипВвода.String)
                filter = string.Format("contains({0},'{1}')", name, val);
            // Дата
            if (типВвода == MetadataRX.ТипВвода.DateTimeOffset)
                filter = string.Format("{0} eq datetime'{1}'", name, val);
            // Логическое
            if (типВвода == MetadataRX.ТипВвода.Boolean)
                filter = string.Format("{0} eq {1}", name, val);


            return filter;
        }

        #region Новый код


        public static List<IEdmEntitySet> ПолучитьВсеНаборы(IEdmModel model)
        {
            var result = new List<IEdmEntitySet>();
            if (model == null)
                return result;

            var elements = model.SchemaElements.ToList();

            if (elements == null || !elements.Any())
                return result;

            var listSort = elements.OfType<IEdmEntityType>().Select(n => n.Name).Cast<string>().ToList();

            listSort.Sort();

            foreach (var item in listSort)
            {
                //if (item.EndsWith("VersionsDto") || item.EndsWith("TrackingDto"))
                //    continue;

                //if (item == "IAssignmentBaseDto")
                //    continue;


                var entity = elements.OfType<IEdmEntityType>().FirstOrDefault(n => n.Name == item);

                if (entity == null)
                    continue;

                //// 1. Это наследник? (у него есть базовый тип)
                //if (entity.BaseType() == null)
                //    continue;

                // 2. Это НЕ абстрактный тип? (чтобы не брать абстрактные базовые классы)
                if (entity.IsAbstract)
                    continue;

                // 3. Ищем EntitySet именно для этого типа
                var entitySet = ПолучитьНабор(model, entity);

                //if (!НужныйТипСущности(entity))
                //    continue;

                // Если у типа нет своего EntitySet — значит, он используется только как свойство/навигация у других.
                // По твоей задаче такие типы нам не нужны.
                if (entitySet == null)
                    continue;

                result.Add(entitySet);
            }

            return result;
        }





        public static List<IEdmEntitySet> УбратьЛишниеНаборы(List<IEdmEntitySet> всеНаборы, List<IEdmStructuredType> базовыеТипы, IEnumerable<NavigationPropertyCollections> типыКоллекции)
        {
            var result = new List<IEdmEntitySet>();

            foreach (var set in всеНаборы)
            {
                var entityType = set.EntityType();
                var baseType = entityType;

                var properties = entityType.Properties();
                var keys = entityType.Key();

                if (entityType.Name == "ICompanyBaseDto")
                {
                    var f = entityType.Name;
                }

                // Если одинаковое колличество или 1, то пропускаем
                if (!properties.Any() || properties.Count() == 1 || properties.Count() == keys.Count())
                    continue;

                // Если есть в базовых тепах, не добавляем
                if (базовыеТипы.Any(i => ((IEdmEntityType)i).Name == entityType.Name))
                    continue;

                if (!типыКоллекции.Any(n => n.Type.Contains(entityType.FullName())))
                    result.Add(set);

                for (int j = 1; baseType != null; j++)
                {
                    var type = baseType;

                    var nameFull = type.FullTypeName();

                    if (!типыКоллекции.Any(n => n.Type.Contains(nameFull)))
                    {
                        if (!result.Contains(set))
                            result.Add(set);
                    }
                    else if (result.Contains(set))
                        result.Remove(set);

                    if (baseType == type)
                        baseType = (IEdmEntityType)baseType.BaseType;
                }
            }

            return result;
        }

        //public static List<string> УбратьЛишнихНаследников(List<IEdmEntitySet> наборы, List<IEdmStructuredType> базовыеТипы, List<string> типы)
        //{
        //    var лист = new List<string>();
        //    foreach (var тип in типы)
        //    {
        //        var item = наборы.First(i => i.Name == тип);
        //        if (!базовыеТипы.Any(i => ((IEdmEntityType)i).Name == item.EntityType().Name) && !лист.Contains(тип))
        //            лист.Add(тип);
        //    }

        //    return лист;
        //}

        //public static List<string> УбратьЛишнихНаследников(List<IEdmEntitySet> наборы, List<IEdmStructuredType> базовыеТипы)
        //{
        //    var лист = new List<string>();
        //    foreach (var тип in типы)
        //    {
        //        var item = наборы.First(i => i.Name == тип);
        //        if (!базовыеТипы.Any(i => ((IEdmEntityType)i).Name == item.EntityType().Name) && !лист.Contains(тип))
        //            лист.Add(тип);
        //    }

        //    return лист;
        //}

        public static List<IEdmStructuredType> ПолучитьВсеБазовыеТипы(List<IEdmEntitySet> всеНаборы)
        {
            var bases = new List<IEdmStructuredType>();

            // Соберём все базовые типы
            foreach (var set in всеНаборы)
            {
                var entityType = set.EntityType();
                var baseType = entityType.BaseType;

                for (int j = 1; baseType != null; j++)
                {
                    var type = baseType;

                    if (!bases.Contains(type))
                        bases.Add(type);

                    if (baseType == type)
                        baseType = baseType.BaseType;
                }
            }

            return bases;
        }

        public static IEnumerable<NavigationPropertyCollections> ПолучитьНавигационноеСвойствоКоллекцию()
        {
            using (Stream stream = MetadataRX.ПолучитьМетаданныеStream())
            {
                XDocument xdoc = XDocument.Load(stream);

                XNamespace edmx = "http://schemas.microsoft.com/ado/2007/06/edmx";
                XNamespace edm = "http://docs.oasis-open.org/odata/ns/edm";

                // Ищем все типы, у которых есть BaseType (значит, они наследники)
                var navProps = xdoc
                               .Descendants().Where(n => n.Name.LocalName == "NavigationProperty")
                //.Where(t => t.Attribute("Name")?.Value == name)
                .Where(t => t.Attribute("Type").Value != null && t.Attribute("Type").Value.StartsWith("Collection("));

                return navProps.Select(t => new NavigationPropertyCollections
                {
                    Name = t.Attribute("Name")?.Value,

                    Parent = new Parent
                    {
                        Name = t.Parent.Attribute("Name")?.Value,
                        BaseType = t.Parent.Attribute("BaseType")?.Value
                    },

                    // Удалим Collection(
                    Type = t.Attribute("Type")?.Value != null ? t.Attribute("Type").Value.Substring(11).TrimEnd(')') : null

                });
            }

        }

        public class NavigationPropertyCollections
        {
            public string Name { get; set; }
            public string Type { get; set; }
            public Parent Parent { get; set; }
        }

        public class Parent
        {
            public string Name { get; set; }
            public string BaseType { get; set; }

        }

        /// <summary>
        /// Возвращает список имён скалярных свойств для всех сущностей (или конкретной, если указать nameFilter).
        /// </summary>
        public static Dictionary<string, List<string>> GetScalarProperties()
        {
            var result = new Dictionary<string, List<string>>();
            using (Stream stream = MetadataRX.ПолучитьМетаданныеStream())
            {
                XDocument xdoc = XDocument.Load(stream);
                var entityTypes = xdoc
                .Descendants().Where(n => n.Name.LocalName == "EntityType")
                // .Where(et => nameFilter == null || et.Attribute("Name")?.Value == nameFilter)
                .ToList();

                foreach (var et in entityTypes)
                {
                    var entityName = et.Attribute("Name")?.Value;
                    var containsMany = et.Attribute("ContainsMany")?.Value;
                    if (string.IsNullOrEmpty(entityName)) continue;

                    var scalarProps = new List<string>();

                    // Property — это всегда скаляр (Edm.String, Edm.Int32 и т. п.)
                    foreach (var prop in et.Elements().Where(n => n.Name.LocalName == "Property"))
                    {
                        var name = prop.Attribute("Name")?.Value;
                        if (!string.IsNullOrEmpty(name))
                            scalarProps.Add(name);
                    }

                    // NavigationProperty — это связи: одиночные или коллекции. Мы их НЕ берём.
                    // Если хочешь отдельно видеть одиночные ссылки — можно добавить отдельный список.

                    result[entityName] = scalarProps;
                }
            }






            return result;
        }


        // Вспомогательный метод для получения полного имени типа
        private static string GetTypeFullName(IEdmTypeReference typeRef)
        {
            if (typeRef is IEdmComplexTypeReference complexRef && complexRef.ComplexDefinition() is IEdmComplexType complexType)
                return $"{complexType.Namespace}.{complexType.Name}";

            if (typeRef is IEdmEntityTypeReference entityRef && entityRef.EntityDefinition() is IEdmEntityType entityType)
                return $"{entityType.Namespace}.{entityType.Name}";

            if (typeRef is IEdmPrimitiveTypeReference primitiveRef)
                return primitiveRef.PrimitiveKind().ToString(); // Или вернуть имя примитива, если нужно

            return typeRef.ToString();
        }



        /// <summary>
        /// Ищет все свойства (включая навигационные), которые ссылаются на указанную сущность.
        /// </summary>
        public static List<string> FindPropertiesReferencingEntity(IEdmModel model, string тип)
        {
            var results = new List<string>();

            var ЭлементEdmМодели = ПолучитьНабор(model, тип);
            var ТипОбъекта = ЭлементEdmМодели.EntityType();

            // 2. Проходим по всем сущностям в модели
            foreach (var entitySet in model.EntityContainer.EntitySets())
            {
                var entityType = entitySet.EntityType() as IEdmEntityType;
                if (entityType == null) continue;

                // Проходим по всем свойствам этой сущности
                foreach (var property in entityType.DeclaredProperties)
                {
                    // Проверяем тип свойства
                    var propertyType = property.Type as IEdmTypeReference;
                    if (!propertyType.IsNullable) // игнорируем null, если нужно
                        continue;

                    // "IOfficialDocumentDto.DeliveredTo (навигация к Region)"

                    // Сценарий А: Свойство - это сама сущность Region (навигационное свойство)
                    if (propertyType.IsEntity() && propertyType.AsEntity().Definition == ТипОбъекта)
                    {
                        results.Add($"{entitySet.Name}|{property.Name}");
                    }

                    // Сценарий Б: Свойство - это коллекция сущностей Region
                    if (propertyType.IsCollection() && propertyType.AsCollection().ElementType().IsEntity())
                    {
                        var elementType = propertyType.AsCollection().ElementType().AsEntity().Definition;
                        if (elementType == ТипОбъекта)
                        {
                            results.Add($"{entitySet.Name}|{property.Name}");
                        }
                    }
                }
            }

            return results;
        }



        #endregion



















        #region Старый код АРХИВ возможностей

        public static Dictionary<string, string> ПолучитьВсеБазовыеТипы()
        {
            using (Stream stream = MetadataRX.ПолучитьМетаданныеStream())
            {
                XDocument xdoc = XDocument.Load(stream);

                XNamespace edmx = "http://schemas.microsoft.com/ado/2007/06/edmx";
                XNamespace edm = "http://docs.oasis-open.org/odata/ns/edmx";

                // Ищем все типы, у которых есть BaseType (значит, они наследники)
                var subtypes = xdoc
                    .Descendants().Where(n => n.Name.LocalName == "EntityType")
                    .Where(t => t.Attribute("BaseType") != null)
                    .Select(t => new
                    {
                        Name = t.Attribute("Name")?.Value,
                        BaseType = t.Attribute("BaseType")?.Value
                    })
                    .ToList().ToDictionary(
                    keySelector: item => item.Name,
                    elementSelector: item => item.BaseType
                    );


                return subtypes;
            }

        }

        public static EntityContainer ПолучитьСписокТиповСущностей()
        {
            using (Stream stream = MetadataRX.ПолучитьМетаданныеStream())
            {
                XDocument xdoc = XDocument.Load(stream);

                // получаем корневой узел
                var edmx = xdoc.Elements();
                var dataServices = edmx.Elements();
                var schema = dataServices.Elements();

                EntityContainer entityContainer = new EntityContainer();

                if (schema != null)
                {
                    var EntitySet = dataServices.Elements().Elements().Where((n) => n.Name.LocalName == "EntityContainer").Elements().Where((n) => n.Name.LocalName == "EntitySet");

                    List<EntitySet> entitySet = new List<EntitySet>();


                    foreach (var item in EntitySet)
                    {
                        EntitySet entity = new EntitySet();
                        List<NavigationPropertyBinding> navigationPropertyBinding = new List<NavigationPropertyBinding>();

                        entity.Name = item.Attributes().Where((a) => a.Name == "Name").FirstOrDefault().Value;
                        entity.EntityType = item.Attributes().Where((a) => a.Name == "EntityType").FirstOrDefault().Value;

                        foreach (var item1 in item.Elements())
                        {
                            NavigationPropertyBinding navigationProperty = new NavigationPropertyBinding();
                            navigationProperty.Path = item1.Attributes().Where((a) => a.Name == "Path").FirstOrDefault().Value;
                            navigationProperty.Target = item1.Attributes().Where((a) => a.Name == "Target").FirstOrDefault().Value;
                            navigationPropertyBinding.Add(navigationProperty);
                        }
                        entity.NavigationPropertyBinding = navigationPropertyBinding;
                        entitySet.Add(entity);
                    }
                    entityContainer.EntitySet = entitySet;
                }
                return entityContainer;
            }
        }

        const string FILENAME = @"C:\Новая папка (2)\ffddd копия.xml";
        public static void Mains()
        {

            //// передаем в конструктор тип класса Person
            //XmlSerializer xmlSerializer = new XmlSerializer(typeof(Edmx));

            //// десериализуем объект
            //using (FileStream fs = new FileStream(FILENAME, FileMode.OpenOrCreate))
            //{
            //    Edmx? person = (Edmx)xmlSerializer.Deserialize(fs);
            //    var dd = person.DataServices.Schema.EntityType;
            //    foreach (var item in dd)
            //    {
            //        var dddd = item;
            //    }
            //}

            //try
            //{
            //    Microsoft.OData.ModelBuilder.
            //    string myxml = File.ReadAllText(FILENAME);

            //    DataServices OdataSchema = new DataServices();
            //    Stream stream = new MemoryStream(Encoding.UTF8.GetBytes(myxml));
            //    XmlSerializer reader = new System.Xml.Serialization.XmlSerializer(typeof(DataServices));
            //    OdataSchema = (DataServices)reader.Deserialize(stream);
            //    foreach (var item in OdataSchema.Schema)
            //    {
            //        var ddd = item;
            //    }
            //}
            //catch (Exception ex)
            //{
            //    MessageBox.Show(ex.GetBaseException().Message);
            //}



        }

        #region Секция со списком типов сущностей

        public class EntityContainer
        {
            public string Name { get; set; }
            public string xmlns { get; set; }

            public List<EntitySet> EntitySet { get; set; }

        }
        public class EntitySet
        {
            public string Name { get; set; }
            public string EntityType { get; set; }
            public List<NavigationPropertyBinding> NavigationPropertyBinding { get; set; }
        }

        public class NavigationPropertyBinding
        {
            public string Path { get; set; }
            public string Target { get; set; }

        }

        #endregion

        public static void ПолучитьИменаФункции()
        {
            using (Stream stream = MetadataRX.ПолучитьМетаданныеStream())
            {


                XDocument xdoc = XDocument.Load(stream);

                // получаем корневой узел
                var edmx = xdoc.Elements();//.Element("schema");
                var dataServices = edmx.Elements();
                var schema = dataServices.Elements();



                if (schema != null)
                {
                    // ЭТА ТЕМА ПОЛНОСЬЮ РАБОЧАЯ. НУЖНО НЕМНОГО ПОСМОТРЕТЬ ДЕБАГЕР
                    var EntityType = dataServices.Elements().Elements().Where((n) => n.Name.LocalName == "EntityType");
                    var EntitySet = dataServices.Elements().Elements().Where((n) => n.Name.LocalName == "EntityContainer").Elements().Where((n) => n.Name.LocalName == "EntitySet");
                    var ComplexType = dataServices.Elements().Elements().Where((n) => n.Name.LocalName == "ComplexType");
                    var Function = dataServices.Elements().Elements().Where((n) => n.Name.LocalName == "Function");
                    var Action = dataServices.Elements().Elements().Where((n) => n.Name.LocalName == "Action");
                    var NavigationPropertyBinding = dataServices.Elements().Elements().Where((n) => n.Name.LocalName == "NavigationPropertyBinding");

                    var ff = dataServices.Elements().Elements().Where((n) => n.Name.LocalName == "EntityContainer");

                    var fff = Function.Attributes();
                    foreach (var f in Function)
                    {
                        var d = f;
                    }


                    // проходим по всем элементам person

                }
            }
        }

        #endregion


    }
}
