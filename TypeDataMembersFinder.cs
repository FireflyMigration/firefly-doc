using System;
using System.Collections.Generic;
using System.Reflection;
using Firefly.Box.UI.Advanced;

namespace Firefly.Box.UI.Designer
{
    interface DataMembersResultCollector
    {
        DataMembersResultCollector AddSelectableNode(Type type,Type parentType);
        DataMembersResultCollector AddChildNode(Type parentType);
        void SetName(string name, Type type);
        void AddMethodNode(string methodName, Type returnType, bool hasParameters,Type parentType);
    }
    class TypeDataMembersFinder
    {
        DataMembersResultCollector _dataMembersResultCollector;

        public TypeDataMembersFinder(DataMembersResultCollector dataMembersResultCollector)
        {
            _dataMembersResultCollector = dataMembersResultCollector;
        }

        public void FindIn(System.Type type, Assembly assembly)
        {
            AddObjectMembers(type, _dataMembersResultCollector, assembly,new HashSet<Type>(), null);
        }

        void AddObjectMembers(System.Type type, DataMembersResultCollector dataMembersResultCollector, Assembly assembly, HashSet<Type> loadedTypes,Type parentType)
        {
            Action<DataMembersResultCollector> addChildren =
                child =>
                {
                    var fieldParams = System.Reflection.BindingFlags.Instance |
                        //System.Reflection.BindingFlags.DeclaredOnly |
                                      System.Reflection.BindingFlags.Public;
                    if (assembly == type.Assembly)
                        fieldParams = fieldParams |
                                      System.Reflection.BindingFlags.NonPublic;


                    foreach (var item in type.GetMembers(fieldParams))
                    {
                        
                        var field = item as FieldInfo;
                        if (field != null)
                        {
                            if (!loadedTypes.Contains(field.FieldType))
                                if (field.IsPublic || field.IsAssembly && field.DeclaringType.Assembly == assembly)
                                {
                                    try
                                    {
                                        child.SetName(field.Name, field.FieldType);
                                        var newLoaded = new HashSet<Type>(loadedTypes);
                                        newLoaded.Add(field.FieldType);
                                        AddObjectMembers(field.FieldType, child, assembly, newLoaded, type);
                                    }
                                    catch (TypeLoadException) { }
                                    catch (System.IO.FileLoadException) { }
                                }
                        }
                        var prop = item as PropertyInfo;
                        if (prop != null)
                        {
                            if (!loadedTypes.Contains(prop.PropertyType) && prop.GetGetMethod() != null)
                                if (prop.GetGetMethod().IsPublic || prop.GetGetMethod().IsAssembly && prop.DeclaringType.Assembly == assembly)
                                {
                                    if (!prop.DeclaringType.Namespace.StartsWith("Firefly") &&
                                    !prop.DeclaringType.Namespace.StartsWith("System") &&
                                    !prop.DeclaringType.Namespace.StartsWith("ENV"))
                                        try
                                        {
                                            child.SetName(prop.Name, prop.PropertyType);
                                            var newLoaded = new HashSet<Type>(loadedTypes);
                                            newLoaded.Add(prop.PropertyType);
                                            AddObjectMembers(prop.PropertyType, child, assembly, newLoaded, type);
                                        }
                                        catch (TypeLoadException) { }
                                        catch (System.IO.FileLoadException) { }
                                }
                        }
                        var method = item as MethodInfo;
                        if (method != null)
                        {
                            if (!method.IsPrivate &&
                          !method.IsFamily &&
                          !method.DeclaringType.Namespace.StartsWith("Firefly") &&
                          !method.DeclaringType.Namespace.StartsWith("System") &&
                          !method.IsGenericMethod &&
                          !(method.IsAssembly && assembly != method.DeclaringType.Assembly) && !method.Name.Contains("AcordingToActivity"))
                            {
                                child.AddMethodNode(method.Name, method.ReturnType, method.GetParameters().Length > 0, type);
                            }
                        }

                    }
                 
                };
            if (type.GetCustomAttributes(typeof(IsDataAttribute), true).Length > 0)
            {
                var x = dataMembersResultCollector.AddSelectableNode(type,parentType);
                addChildren(x);

            }
            if (type.GetCustomAttributes(typeof(ContainsDataAttribute), true).Length > 0)
            {
                DataMembersResultCollector child = dataMembersResultCollector.AddChildNode(parentType);
                addChildren(child);


            }
        }
    }
}
