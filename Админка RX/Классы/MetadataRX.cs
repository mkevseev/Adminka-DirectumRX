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
        private static readonly Properties.Settings Параметры = Properties.Settings.Default;

        #region Метаданные

        /// <summary>
        /// Метаданные в виде XML. Без аргументов — параметры берутся из настроек.
        /// </summary>
        public static XmlDocument ПолучитьМетаданные(string url = null, string login = null, string password = null)
        {
            using (var поток = ПолучитьМетаданныеStream(url, login, password))
            using (var reader = new StreamReader(поток))
            {
                var xmlDoc = new XmlDocument();
                xmlDoc.LoadXml(reader.ReadToEnd());
                xmlDoc.Save(@"C:\Новая папка (2)\ff.xml");
                return xmlDoc;
            }
        }

        /// <summary>
        /// Поток с метаданными. Без аргументов — параметры берутся из настроек.
        /// При ошибке возвращает null.
        /// </summary>
        public static Stream ПолучитьМетаданныеStream(string url = null, string login = null, string password = null)
        {
            url = url ?? Параметры.Ссылка;
            login = login ?? Параметры.Логин;
            password = password ?? Параметры.Пароль;

            var metadataUrl = url.TrimEnd('/') + "/integration/odata/$metadata";

            try
            {
                var request = (HttpWebRequest)WebRequest.Create(metadataUrl);
                request.Credentials = CredentialCache.DefaultCredentials;

                var authenticationHeaderValue = Convert.ToBase64String(Encoding.UTF8.GetBytes($"{login}:{password}"));
                request.Headers.Add("Authorization", "Basic " + authenticationHeaderValue);

                var response = (HttpWebResponse)request.GetResponse();
                return response.GetResponseStream();
            }
            catch (WebException ex)
            {
                if (ex.Response is HttpWebResponse httpResponse)
                    MessageBox.Show($"Ошибка с кодом: {httpResponse.StatusCode}");
                MessageBox.Show($"Сообщение: {ex.Message}");
                return null;
            }
        }

        /// <summary>
        /// EDM-модель метаданных. Без аргументов — параметры берутся из настроек.
        /// </summary>
        public static IEdmModel ПолучитьEdmМодель(string url = null, string login = null, string password = null)
        {
            using (var поток = ПолучитьМетаданныеStream(url, login, password))
            {
                if (поток == null)
                    return null;

                var reader = new XmlTextReader(поток);
                return CsdlReader.Parse(reader);
            }
        }

        /// <summary>
        /// Загрузка XML метаданных: из переданного потока либо повторным запросом к серверу.
        /// </summary>
        private static XDocument ЗагрузитьXml(Stream поток)
        {
            if (поток != null)
                return XDocument.Load(поток);

            using (var stream = ПолучитьМетаданныеStream())
                return XDocument.Load(stream);
        }

        #endregion

        #region Наборы и типы

        public static List<string> ПолучитьТипыСущностей(IEdmModel edm)
        {
            var значения = new List<string>();

            foreach (var elem in edm.EntityContainer.EntitySets().OrderBy(e => e.Name))
            {
                var типСущности = (IEdmEntityType)elem.EntityType();

                var реквизиты = ПолучитьВсеРеквизитыТипа(типСущности, new List<IEdmProperty>());

                // Если реквизитов нет или только ИД — пропускаем.
                if (реквизиты.Count <= 1)
                    continue;

                if (!НужныйТипСущности(типСущности))
                    continue;

                значения.Add(elem.Name);
            }

            return значения;
        }

        public static IEdmEntitySet ПолучитьНабор(IEdmModel edm, string имя)
        {
            return edm.FindDeclaredEntitySet(имя);
        }

        public static IEdmEntitySet ПолучитьНабор(IEdmModel model, IEdmEntityType entityType)
        {
            // Проходим по всем контейнерам в модели.
            return model.SchemaElements.OfType<IEdmEntityContainer>()
                .SelectMany(c => c.EntitySets())
                .FirstOrDefault(s => s.EntityType() == entityType);
        }

        public static IEdmEntitySet ПолучитьРеквизитыТипаРеквизита(IEdmModel edm, string имя)
        {
            return edm.EntityContainer.Elements.OfType<IEdmEntitySet>()
                .FirstOrDefault(e => e.EntityType().Name == имя);
        }

        public static List<string> ПолучитьИменаНаследников(IEdmModel edm, string тип)
        {
            var значения = new List<string>();

            var набор = ПолучитьНабор(edm, тип);
            if (набор == null)
                return значения;

            var типСущности = набор.EntityType() as IEdmEntityType;

            // 10 наследников
            for (int уровень = 0; уровень < 9 && типСущности != null; уровень++)
            {
                var наборТипа = ПолучитьРеквизитыТипаРеквизита(edm, типСущности.Name);
                if (наборТипа != null && наборТипа.Name != тип)
                    значения.Add(наборТипа.Name);

                типСущности = типСущности.BaseType as IEdmEntityType;
            }

            return значения;
        }

        public static List<string> ПолучитьИменаНаследников(IEdmModel edm, string основнойТип, string тип, List<string> list, IDictionary<string, string> типИТипыСущности)
        {
            if (string.IsNullOrEmpty(тип))
                return list;

            var набор = ПолучитьНабор(edm, тип);
            if (набор == null)
                return list;

            var типСущности = набор.EntityType() as IEdmEntityType;

            string имяСущности;
            типИТипыСущности.TryGetValue(типСущности.Name, out имяСущности);

            if (основнойТип != имяСущности)
                list.Add(имяСущности);

            var базовый = типСущности.BaseType as IEdmEntityType;
            if (базовый == null)
                return list;

            string имяБазового;
            типИТипыСущности.TryGetValue(базовый.Name, out имяБазового);
            return ПолучитьИменаНаследников(edm, основнойТип, имяБазового, list, типИТипыСущности);
        }

        public static IDictionary<string, string> ПолучитьТипыИТипыСущности(IEdmModel edm, List<string> типыСущностей)
        {
            var типыСущностиИТип = new Dictionary<string, string>();

            foreach (var тип in типыСущностей)
            {
                var набор = ПолучитьНабор(edm, тип);
                if (набор == null)
                    continue;

                var имяТипа = набор.EntityType().Name;
                if (!типыСущностиИТип.ContainsKey(имяТипа))
                    типыСущностиИТип.Add(имяТипа, тип);
            }

            return типыСущностиИТип;
        }

        public static IEdmStructuredType ПолучитьСтруктурированныйТип(IEdmEntitySet entity)
        {
            return entity.EntityType();
        }

        #endregion

        #region Реквизиты

        public static bool БазовыйТип(string тип)
        {
            switch (тип)
            {
                case "String":
                case "Boolean":
                case "DateTimeOffset":
                case "Int32":
                case "Int64":
                case "Double":
                case "Guid":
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
            типВвода = Enum.TryParse(типОбычногоРеквизита, out ТипВвода результат) && результат != ТипВвода.Все
                ? результат
                : ТипВвода.Все;
        }

        public static string ПолучитьИмяТипаРеквизита(IEdmProperty property)
        {
            if (property.PropertyKind == EdmPropertyKind.Structural)
                return ((IEdmPrimitiveType)property.Type.Definition).Name;

            return ((IEdmEntityType)property.Type.Definition).Name;
        }

        public static IDictionary<string, object> ПолучитьВсеРеквизитыТипа(IEdmStructuredType edmType, IDictionary<string, object> лист)
        {
            var тип = edmType;
            while (тип != null)
            {
                foreach (IEdmProperty property in тип.DeclaredProperties)
                {
                    if (лист.ContainsKey(property.Name))
                        continue;

                    лист.Add(property.Name, ПолучитьИмяТипаРеквизита(property));
                }
                тип = тип.BaseType;
            }

            return лист;
        }

        public static List<IEdmProperty> ПолучитьВсеРеквизитыТипа(IEdmStructuredType edmType, List<IEdmProperty> лист)
        {
            var тип = edmType;
            while (тип != null)
            {
                лист.AddRange(тип.DeclaredProperties);
                тип = тип.BaseType;
            }

            return лист;
        }

        public static ТипРеквизита? ПолучитьТипРеквизита(IEdmProperty property)
        {
            if (property == null)
                return null;

            switch (property.Type.Definition.TypeKind)
            {
                case EdmTypeKind.Primitive:
                    return ТипРеквизита.Обычный;
                case EdmTypeKind.Entity:
                    return ТипРеквизита.Сущность;
                case EdmTypeKind.Collection:
                    return ТипРеквизита.Коллекция;
                default:
                    return null;
            }
        }

        public enum ТипРеквизита
        {
            Обычный,
            Сущность,
            Коллекция
        }

        private static readonly string[] ИсключаемыеТипы =
        {
            "Sungero.IntegrationService.Models.Generated.Workflow", // Задачи и задания
            "IOfficialDocumentTrackingDto",
            "IElectronicDocumentVersionsDto", // Версии документа (есть примеры как добавлять, не тут уж точно)
            "IGroupRecipientLinksDto"
        };

        public static bool НужныйТипСущности(IEdmEntityType тип)
        {
            var текущий = (IEdmStructuredType)тип;
            while (текущий != null)
            {
                var полноИмя = ((IEdmEntityType)текущий).FullName();
                if (ИсключаемыеТипы.Any(т => полноИмя.Contains(т)))
                    return false;

                текущий = текущий.BaseType;
            }

            return true;
        }

        public static async Task<IDictionary<string, object>> Поиск(ODataClient oDataClient, IEdmModel edmModel, string Имя, string[] ДопРеквизиты, List<string> РеквизитыСравнения)
        {
            // Заглушка: пока ничего не ищет и всегда возвращает пустой результат.
            return new Dictionary<string, object>();
        }

        public static string РусскоеИмяРеквизита(IEdmModel edm, string имяРеквизита, string типРеквизита, string типСущности)
        {
            string имя = string.Empty;
            var Файлы = Параметры.Файлы;

            var типы = ПолучитьИменаНаследников(edm, типСущности);

            foreach (var тип in типы)
            {
                var набор = ПолучитьНабор(edm, тип);
                if (набор == null)
                    continue;

                var имяТипа = набор.EntityType().Name;
                if (!Файлы.Tables.Contains(имяТипа))
                    continue;

                var tab = Файлы.Tables[имяТипа];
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

            return имя;
        }

        public static string ПолучитьИмяТипаСущности(string типСущности)
        {
            if (!string.IsNullOrEmpty(типСущности)
                && типСущности.StartsWith("I")
                && типСущности.EndsWith("Dto")
                && типСущности.Length > 4)
                return типСущности.Substring(1, типСущности.Length - 4);

            return string.Empty;
        }

        public static string ПолучитьСтрокуФильтра(MetadataRX.ТипВвода типВвода, string name, object val)
        {
            switch (типВвода)
            {
                case ТипВвода.Int32:
                case ТипВвода.Int64:
                case ТипВвода.Double:
                case ТипВвода.Boolean:
                    return string.Format("{0} eq {1}", name, val);

                case ТипВвода.Guid:
                    return string.Format("{0} eq guid'{1}'", name, val);

                case ТипВвода.String:
                    return string.Format("contains({0},'{1}')", name, val);

                case ТипВвода.DateTimeOffset:
                    return string.Format("{0} eq datetime'{1}'", name, val);

                default:
                    return string.Empty;
            }
        }

        #endregion

        #region Новый код

        public static List<IEdmEntitySet> ПолучитьВсеНаборы(IEdmModel model)
        {
            var result = new List<IEdmEntitySet>();
            if (model == null)
                return result;

            // Неабстрактные типы, у которых есть свой EntitySet. GroupBy — на случай
            // одинаковых имён типов в разных пространствах имён (берётся первый).
            foreach (var тип in model.SchemaElements.OfType<IEdmEntityType>()
                         .Where(t => !t.IsAbstract)
                         .GroupBy(t => t.Name)
                         .Select(g => g.First())
                         .OrderBy(t => t.Name))
            {
                // Если у типа нет своего EntitySet — значит, он используется только
                // как свойство/навигация у других. Такие нам не нужны.
                var entitySet = ПолучитьНабор(model, тип);
                if (entitySet != null)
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
                var properties = entityType.Properties().ToList();
                var keys = entityType.Key().ToList();

                // Если реквизитов нет, один или все реквизиты — ключи, то пропускаем.
                if (properties.Count == 0 || properties.Count == 1 || properties.Count == keys.Count)
                    continue;

                // Если тип есть в базовых типах, не добавляем.
                if (базовыеТипы.Any(i => ((IEdmEntityType)i).Name == entityType.Name))
                    continue;

                // Тип выбрасывается, если он сам или любой его предок встречается в типах коллекций.
                var тип = entityType;
                var используется = false;
                while (тип != null && !используется)
                {
                    var полноИмя = тип.FullTypeName();
                    используется = типыКоллекции.Any(n => n.Type.Contains(полноИмя));
                    тип = тип.BaseType as IEdmEntityType;
                }

                if (!используется)
                    result.Add(set);
            }

            return result;
        }

        public static List<IEdmStructuredType> ПолучитьВсеБазовыеТипы(List<IEdmEntitySet> всеНаборы)
        {
            var bases = new List<IEdmStructuredType>();

            // Соберём все базовые типы.
            foreach (var set in всеНаборы)
            {
                var базовый = set.EntityType().BaseType;
                while (базовый != null)
                {
                    if (!bases.Contains(базовый))
                        bases.Add(базовый);

                    базовый = базовый.BaseType;
                }
            }

            return bases;
        }

        public static IEnumerable<NavigationPropertyCollections> ПолучитьНавигационноеСвойствоКоллекцию(Stream поток = null)
        {
            var xdoc = ЗагрузитьXml(поток);

            // Ищем все навигационные свойства-коллекции.
            var navProps = xdoc
                .Descendants().Where(n => n.Name.LocalName == "NavigationProperty")
                .Where(t => t.Attribute("Type")?.Value != null && t.Attribute("Type").Value.StartsWith("Collection("));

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
        public static Dictionary<string, List<string>> GetScalarProperties(Stream поток = null)
        {
            var result = new Dictionary<string, List<string>>();
            var xdoc = ЗагрузитьXml(поток);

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

            var набор = ПолучитьНабор(model, тип);
            var типОбъекта = набор.EntityType();

            // Проходим по всем сущностям в модели.
            foreach (var entitySet in model.EntityContainer.EntitySets())
            {
                var entityType = entitySet.EntityType() as IEdmEntityType;
                if (entityType == null) continue;

                // Проходим по всем свойствам этой сущности.
                foreach (var property in entityType.DeclaredProperties)
                {
                    // Проверяем тип свойства.
                    var propertyType = property.Type;
                    if (!propertyType.IsNullable) // игнорируем null, если нужно
                        continue;

                    // "IOfficialDocumentDto.DeliveredTo (навигация к Region)"

                    // Сценарий А: Свойство — это сама сущность Region (навигационное свойство)
                    if (propertyType.IsEntity() && propertyType.AsEntity().Definition == типОбъекта)
                    {
                        results.Add($"{entitySet.Name}|{property.Name}");
                    }

                    // Сценарий Б: Свойство — это коллекция сущностей Region
                    if (propertyType.IsCollection() && propertyType.AsCollection().ElementType().IsEntity())
                    {
                        var elementType = propertyType.AsCollection().ElementType().AsEntity().Definition;
                        if (elementType == типОбъекта)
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
