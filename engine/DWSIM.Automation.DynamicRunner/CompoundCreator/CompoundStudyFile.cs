//    Reads and writes the studies of the Compound Creator.
//    Copyright 2026 Daniel Wagner Oliveira de Medeiros
//
//    This file is part of DWSIM.
//
//    DWSIM is free software: you can redistribute it and/or modify
//    it under the terms of the GNU General Public License as published by
//    the Free Software Foundation, either version 3 of the License, or
//    (at your option) any later version.
//
//    DWSIM is distributed in the hope that it will be useful,
//    but WITHOUT ANY WARRANTY; without even the implied warranty of
//    MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.  See the
//    GNU General Public License for more details.
//
//    You should have received a copy of the GNU General Public License
//    along with DWSIM.  If not, see <http://www.gnu.org/licenses/>.

using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using DWSIM.SharedClasses.DataRegression.Files;
using DWSIM.Thermodynamics.BaseClasses;
using Newtonsoft.Json;

namespace DWSIM.Automation.DynamicRunner.CompoundCreator
{
    /// <summary>
    /// Reads and writes the studies of the Compound Creator. A study is saved as JSON (.dwcsd2). The reader also takes
    /// the binary studies (.dwcsd) of DWSIM 2 to 6, without the binary formatter of .NET.
    /// </summary>
    public static class CompoundStudyFile
    {
        /// <summary>The extensions that the open dialogs offer.</summary>
        public static readonly string[] Extensions = { ".dwcsd2", ".dwcsd" };

        public static CompoundCreatorCase Load(string path)
        {
            var c = Read(File.ReadAllBytes(path));
            c.Filename = path;
            return c;
        }

        public static CompoundCreatorCase Read(byte[] bytes)
        {
            CompoundCreatorCase c;
            if (LegacyBinaryReader.LooksLikeBinary(bytes))
            {
                c = FromLegacy(LegacyBinaryReader.ReadRoot(new MemoryStream(bytes)));
            }
            else
            {
                var text = Encoding.UTF8.GetString(bytes).TrimStart('﻿');
                c = JsonConvert.DeserializeObject<CompoundCreatorCase>(text);
                if (c == null) throw new InvalidDataException(Localization.L10n.T("The file doesn't contain a Compound Creator study."));
            }
            c.Normalize();
            return c;
        }

        public static void Save(CompoundCreatorCase c, string path)
        {
            c.Filename = path;
            c.cp.CompCreatorStudyFile = path;
            File.WriteAllText(path, ToJson(c), new UTF8Encoding(false));
        }

        public static string ToJson(CompoundCreatorCase c)
        {
            return JsonConvert.SerializeObject(c, Formatting.Indented);
        }

        // ---------------------------------------------------------------------
        // The binary studies
        // ---------------------------------------------------------------------

        private static CompoundCreatorCase FromLegacy(object root)
        {
            var rec = root as LegacyBinaryReader.ClassRecord;
            if (rec == null || !rec.TypeName.EndsWith(".CompoundGeneratorCase", StringComparison.Ordinal))
                throw new InvalidDataException(Localization.L10n.T("The file doesn't contain a Compound Creator study."));
            var c = new CompoundCreatorCase();
            foreach (var f in typeof(CompoundCreatorCase).GetFields())
            {
                if (!rec.Members.TryGetValue(f.Name, out var value) || value == null) continue;
                try
                {
                    if (f.Name == "cp")
                    {
                        if (value is LegacyBinaryReader.ClassRecord cpr) c.cp = ToConstantProperties(cpr);
                    }
                    else if (f.FieldType == typeof(List<double[]>))
                    {
                        f.SetValue(c, ToList(value).Select(ToDoubles).Where(d => d != null).ToList());
                    }
                    else if (f.FieldType == typeof(List<int[]>))
                    {
                        f.SetValue(c, ToList(value).Select(ToDoubles).Where(d => d != null).Select(d => d.Select(v => (int)v).ToArray()).ToList());
                    }
                    else if (IsSimple(f.FieldType))
                    {
                        f.SetValue(c, System.Convert.ChangeType(value, f.FieldType, CultureInfo.InvariantCulture));
                    }
                }
                catch
                {
                    // a member that doesn't read keeps its default
                }
            }
            return c;
        }

        /// <summary>
        /// The compound of a binary study. The members are matched to the fields and properties of the compound by name
        /// (an automatic property keeps its value in a field named after it with an underscore), and those that don't
        /// match or don't convert keep their defaults.
        /// </summary>
        private static ConstantProperties ToConstantProperties(LegacyBinaryReader.ClassRecord rec)
        {
            var cp = new ConstantProperties();
            var type = typeof(ConstantProperties);
            const BindingFlags flags = BindingFlags.Public | BindingFlags.Instance | BindingFlags.IgnoreCase;
            foreach (var m in rec.Members)
            {
                var name = m.Key;
                var plus = name.LastIndexOf('+');
                if (plus >= 0) name = name.Substring(plus + 1);
                if (name.StartsWith("<") && name.Contains(">")) name = name.Substring(1, name.IndexOf('>') - 1);
                name = name.TrimStart('_');
                try
                {
                    var prop = type.GetProperty(name, flags);
                    if (prop != null && prop.CanWrite)
                    {
                        var v = ConvertMember(m.Value, prop.PropertyType);
                        if (v != null || !prop.PropertyType.IsValueType) prop.SetValue(cp, v);
                        continue;
                    }
                    var field = type.GetField(name, flags);
                    if (field != null)
                    {
                        var v = ConvertMember(m.Value, field.FieldType);
                        if (v != null || !field.FieldType.IsValueType) field.SetValue(cp, v);
                    }
                }
                catch
                {
                }
            }
            return cp;
        }

        private static object ConvertMember(object value, Type target)
        {
            if (value == null) return null;
            var under = Nullable.GetUnderlyingType(target) ?? target;
            if (IsSimple(under))
            {
                if (value is LegacyBinaryReader.ClassRecord) return null;
                return System.Convert.ChangeType(value, under, CultureInfo.InvariantCulture);
            }
            if (target == typeof(SortedList))
            {
                var rec = value as LegacyBinaryReader.ClassRecord;
                if (rec == null) return null;
                var list = new SortedList();
                var keys = ToList(rec.Members.TryGetValue("keys", out var k) ? k : null);
                var values = ToList(rec.Members.TryGetValue("values", out var v) ? v : null);
                var size = rec.Members.TryGetValue("_size", out var s) ? System.Convert.ToInt32(s, CultureInfo.InvariantCulture) : keys.Count;
                for (var i = 0; i < Math.Min(size, Math.Min(keys.Count, values.Count)); i++)
                    if (keys[i] != null) list[keys[i]] = values[i];
                return list;
            }
            if (target == typeof(double[]))
                return ToDoubles(value);
            return null;
        }

        private static bool IsSimple(Type t)
        {
            return t.IsPrimitive || t == typeof(string) || t == typeof(decimal) || t == typeof(DateTime);
        }

        /// <summary>The items of a list of the file: an array, or an ArrayList with its items and its size.</summary>
        private static List<object> ToList(object value)
        {
            var result = new List<object>();
            if (value == null) return result;
            if (value is LegacyBinaryReader.ClassRecord rec)
            {
                var items = rec.Members.TryGetValue("_items", out var it) ? it as IList : null;
                var size = rec.Members.TryGetValue("_size", out var s) ? System.Convert.ToInt32(s, CultureInfo.InvariantCulture) : items?.Count ?? 0;
                if (items == null) return result;
                for (var i = 0; i < Math.Min(size, items.Count); i++) result.Add(items[i]);
                return result;
            }
            if (value is IList list)
                foreach (var o in list) result.Add(o);
            return result;
        }

        private static double[] ToDoubles(object value)
        {
            if (value is IList list && !(value is string))
            {
                var d = new double[list.Count];
                for (var i = 0; i < list.Count; i++)
                {
                    try { d[i] = System.Convert.ToDouble(list[i], CultureInfo.InvariantCulture); }
                    catch { d[i] = double.NaN; }
                }
                return d;
            }
            return null;
        }
    }
}
