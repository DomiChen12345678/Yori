
#region: Using
using Demo3D.Common;
using Demo3D.Native;
using Demo3D.QuickLogic;
using Demo3D.Utilities;
using Demo3D.Visuals;
using Microsoft.DirectX;
using System;
using System.Reflection;
using System.Collections;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.ComponentModel;
using System.IO;
using System.Text.RegularExpressions;
#endregion

#region History
/*

	1.0.0.3 2017.06.07
		-Fixed location in FindCreateConnector. Was transforming Face.Point from Face, which caused 2 x offset
	1.0.0.2 2017.06.07
		-Fixed Child<T>, so if existing child was wrong type, it is deleted and replaced
		-Fixed SortByVector, removed Math.Abs from distA and distB
*/
#endregion

[assembly: AssemblyVersion("1.0.1950.1534")]
namespace Demo3D.Components
{
    public class ComponentUtils : NativeObject
    {
        /// <summary>
        /// ComponentUitls
        /// </summary>
        /// 

        [Auto, Category("About"), Description("Script Version"), ReadOnly(true)]
        SimplePropertyValue<String> Version;
        [Auto, Category("About"), Description("Script Version Date UTC"), ReadOnly(true)]
        SimplePropertyValue<String> VersionDate;

        #region Reset & Initialization
        public ComponentUtils(Visual sender) : base(sender)
        {
            Version.Value = Assembly.GetExecutingAssembly().GetName().Version.ToString();
            VersionDate.Value = DateFromVersion(Version.Value);
            //print(GetNewVersion());
        }
        #endregion

        #region Custom Property Helpers

        public static void CleanCustomProperties(Visual visual)
        {
            var no = visual.NativeObject;
            var type = no.GetType();
            var props = type.GetRuntimeFields();
            var customProps = visual.CustomProperties;
            var names = new List<String>();
            var needsRecompile = false;
            foreach (var p in customProps)
            {
                names.Add(p.Name);
            }
            var keepNames = new List<String>();
            foreach (var p in props)
            {
                var isCustomProp = typeof(BaseCustomPropertyValue).IsAssignableFrom(p.FieldType);
                if (isCustomProp)
                {
                    var name = p.Name;
                    var typeString = p.GetValue(no).GetType().ToString();
                    var inner = typeString.Substring(typeString.IndexOf('[') + 1, (typeString.IndexOf(']') - typeString.IndexOf('[') - 1));
                    var innerType = Type.GetType(inner);
                    var existingCP = visual.GetCustomProperty(name);
                    if (existingCP != null && existingCP.Type != innerType)
                    {
                        needsRecompile = true;
                        visual.RemoveCustomProperty(name);
                    }
                    names.Remove(p.Name);
                }

            }
            if (names.Count > 0) { needsRecompile = true; }
            foreach (var n in names)
            {
                visual.RemoveCustomProperty(n);
            }
            if (needsRecompile)
            {
                var script = visual.Script;
                var noName = type.Name;
                visual.NativeTypeName = "";
                visual.Script = null;
                visual.SetScriptNativeTypeName(visual.Script, noName);
            }

        }

        /// <summary>
        /// Returns a list of the names of all the Custom Properties defined by the NativeObject of the given type.
        /// </summary>
        /// <param name="nativeObject"></param>
        /// <returns></returns>
        public static List<string> GetNativeCustomProperties(Object nativeObject)
        {
            var list = new List<string>();
            var t = nativeObject.GetType();
            var cpType = typeof(BaseCustomPropertyValue);
            foreach (var p in t.GetRuntimeFields())
            {
                if (cpType.IsAssignableFrom(p.FieldType))
                {
                    list.Add(p.Name);
                }
            }
            return list;
        }
        public static string[] PropertiesFromType(object atype)
        {
            if (atype == null) return new string[] { };
            Type t = atype.GetType();
            PropertyInfo[] props = t.GetProperties();
            List<string> propNames = new List<string>();
            foreach (PropertyInfo prp in props)
            {
                propNames.Add(prp.Name);
            }
            return propNames.ToArray();
        }

        /// <summary>
        /// Set the SimpleProperties list on the given owner to exactly the property names in the names List
        /// </summary>
        /// <param name="owner"></param>
        /// <param name="names"></param>
        public static void SetSimpleProperties(Visual owner, List<String> names)
        {
            owner.SimpleProperties.Aliases.Clear();
            var newAliases = new ArrayList();
            foreach (String name in names)
            {
                if (owner.HasProperty(name))
                {
                    newAliases.Add(new PropertyAlias(owner.SimpleProperties, name, name));
                }
            }

            owner.SimpleProperties.Aliases = newAliases;
        }

        /// <summary>
        /// Find/Create an enum CustomProperty. Use this in an OnReset or OnInitialize or on the Constructor of a component,
        /// where the [Auto] SimpleProperty<CustomEnumeration> PropName; method was used.
        /// This will ensure the proper initialization of the CustomProperty.
        /// </summary>
        /// <param name="owner"></param>
        /// <param name="name"></param>
        /// <param name="allowedValues"></param>
        /// <param name="initialValue"></param>
        /// <param name="description"></param>
        /// <param name="category"></param>
        /// <returns></returns>
        public static CustomProperty FindCreateCustomEnum(Visual owner, String name, ArrayList allowedValues, String initialValue, String description, String category)
        {
            var cp = owner.FindCustomProperty(name);
            if (cp == null)
            {
                cp = owner.AddSimpleProperty(name, new Demo3D.Utilities.CustomEnumeration(allowedValues, initialValue), description);
            }
            var ce = cp.Value as CustomEnumeration;

            if (ce.AllowedValues != allowedValues)
            {
                ce.AllowedValues = allowedValues;
            }

            if (String.IsNullOrEmpty(ce.Value))
            {
                ce.Value = initialValue;
            }

            cp.Description = description;
            cp.Category = category;
            return cp;
        }

        /// <summary>
        /// Find/Create a Procedure CustomProperty. Use this in an OnReset or OnInitialize or on the Constructor of a component,
        /// where the [Auto] SimpleProperty<Procedure> PropName; method was used.
        /// This will ensure the proper initialization of the CustomProperty.
        /// </summary>
        /// <param name="owner"></param>
        /// <param name="name"></param>
        /// <param name="format"></param>
        /// <param name="description"></param>
        /// <param name="category"></param>
        /// <returns></returns>
        public static CustomProperty FindCreateProcedure(Visual owner, String name, String format, String description, String category)
        {
            Procedure proc = null;
            var cp = owner.FindCustomProperty(name);
            if (cp != null && cp.Type == typeof(Procedure))
            {
                proc = cp.Value as QuickLogic.Procedure;
            }

            if (proc == null || proc.ParameterFormat != format)
            {
                var newProc = new Demo3D.QuickLogic.Procedure();
                newProc.ParameterFormat = format;
                cp = owner.AddSimpleProperty(name, newProc, description);
            }

            cp.Description = description;
            cp.Category = category;
            return cp;
        }

        /// <summary>
        /// Find/Create a Procedure CustomProperty. Use this in an OnReset or OnInitialize or on the Constructor of a component,
        /// where the [Auto] SimpleProperty<Procedure> PropName; method was used.
        /// This will ensure the proper initialization of the CustomProperty.
        /// </summary>
        /// <param name="owner"></param>
        /// <param name="name"></param>
        /// <param name="format"></param>
        /// <returns></returns>
        public static CustomProperty FindCreateProcedure(Visual owner, String name, String format)
        {
            Procedure proc = null;
            var cp = owner.FindCustomProperty(name);
            var description = cp != null ? cp.Description : "";
            var category = cp != null ? cp.Category : "";
            return FindCreateProcedure(owner, name, format, description, category);
        }

        /// <summary>
        /// Find/Create a Random CustomProperty. Use this in an OnReset or OnInitialize or on the Constructor of a component,
        /// where the [Auto] SimpleProperty<Random> PropName; method was used.
        /// This will ensure the proper initialization of the CustomProperty.
        /// </summary>
        /// <param name="owner"></param>
        /// <param name="name"></param>
        /// <param name="min"></param>
        /// <param name="max"></param>
        /// <param name="description"></param>
        /// <param name="category"></param>
        /// <returns></returns>
        public static CustomProperty FindCreateRandom(Visual owner, String name, double min, double max, String description, String category)
        {
            var cp = owner.FindCustomProperty(name);
            if (cp == null)
            {
                var newRand = new Demo3D.Common.Random.ContinuousUniformDistribution(owner.Document.GeneratorRegistry);
                newRand.Minimum = min;
                newRand.Maximum = max;
                cp = owner.AddSimpleProperty(name, newRand, description);
            }
            var rand = cp.Value as Demo3D.Common.Random.ContinuousUniformDistribution;
            var isSet = true;
            try
            {
                var _min = rand.Minimum;
            }
            catch (Exception e)
            {
                isSet = false;
            }

            if (!isSet)
            {
                var newRand = new Demo3D.Common.Random.ContinuousUniformDistribution(owner.Document.GeneratorRegistry);
                newRand.Minimum = min;
                newRand.Maximum = max;
                owner.AddSimpleProperty(name, newRand, description);
            }

            cp.Description = description;
            cp.Category = category;
            return cp;
        }

        #endregion

        #region ScriptFunction Utils
        /// <summary>
        /// Clears the values of all CustomProperties of Types Visual and VisualList.
        /// Clears all Connector connections. Prompts user before comitting, with chance to cancel the operation.
        /// </summary>
        /// <param name="owner"></param>
        public static void ClearReferences(Visual owner)
        {
            if (System.Windows.Forms.MessageBox.Show("Clear all Visual References and Connections?", "Confirm", MessageBoxButtons.OKCancel) != DialogResult.OK)
            {
                return;
            }
            // Clear VisualReferences
            var vr = owner.CustomProperties.ToList<CustomProperty>().Where((a) => a.Type == typeof(VisualReference));
            foreach (CustomProperty vrp in vr)
            {
                if (vrp.Hidden == false)
                {
                    vrp.Value = new VisualReference();
                }
            }

            // Clear VisualLists
            var vl = owner.CustomProperties.ToList<CustomProperty>().Where((a) => a.Type == typeof(VisualList));
            foreach (CustomProperty vlp in vl)
            {
                if (vlp.Hidden == false)
                {
                    vlp.Value = new VisualList();
                }
            }

            // Clear Connectors
            foreach (Connector con in owner.Connectors)
            {
                con.DisconnectAll();
            }
        }
        /// <summary>
        /// Clears the logic from all CustomProperties of Type Procedure
        /// Prompts user before comitting, with chance to cancel the operation.
        /// </summary>
        /// <param name="owner"></param>
        public static void ClearProcedures(Visual owner)
        {
            if (System.Windows.Forms.MessageBox.Show("Clear all custom logic?", "Confirm", MessageBoxButtons.OKCancel) != DialogResult.OK)
            {
                return;
            }

            var procedures = GetProcedures(owner);
            foreach (CustomProperty cp in procedures)
            {
                owner.RemoveCustomProperty(cp.Name);
            }
        }
        #region: Copy Procedure

        /// <summary>
        /// Operation for copying QuickLogic from any CustomProperties of Type Procedure (from this component),
        /// and paste the selected logic to multiple other components that have the same script, and matching Procedure CustomProperties (matched by name).
        /// Launches a series of GUI controls to guide the user through the operation.
        /// </summary>
        /// <param name="sender"></param>
        public static void CopyProcedureOperation(Visual sender)
        {
            var app = sender.Document.App;
            var form = new Form();
            form.Name = "Copy/Paste Procedure";
            form.Width = 400;
            form.Height = 300;

            form.StartPosition = FormStartPosition.Manual;

            form.Location = app.MainWindow.CurrentLocation;

            var choices = new List<Tuple<CheckBox, CustomProperty>>();

            var group = new GroupBox();
            group.Text = "Select Procedures to Copy";
            group.Width = 360;
            group.Height = 200;
            group.Location = new Point(10, 10);
            var panel = new Panel();
            panel.AutoScroll = true;
            panel.Width = 340;
            panel.Height = 170;
            panel.Location = new Point(10, 20);

            var b_cancel = new Button();
            b_cancel.Text = "Cancel";
            b_cancel.Location = new Point(group.Left, group.Bottom + 5);
            b_cancel.Click += (s, e) => { form.Dispose(); app.Redraw(); };
            form.Controls.Add(b_cancel);

            var b_next = new Button();
            b_next.Text = "Next";
            b_next.Location = new Point((group.Right - b_next.Width), group.Bottom + 5);
            b_next.Click += (s, e) => B_next_Click(s, e, sender, form, choices);
            form.Controls.Add(b_next);

            var procedures = GetProcedures(sender);

            int y = 15;
            foreach (var p in procedures)
            {
                var cb = new CheckBox();
                cb.Text = p.Name;
                cb.Width = 300;
                cb.Location = new Point(10, y);
                panel.Controls.Add(cb);
                choices.Add(new Tuple<CheckBox, CustomProperty>(cb, p));

                y += 20;
            }

            group.Controls.Add(panel);
            form.Controls.Add(group);
            form.Show(sender.Document.App.MainWindow);
            form.TopMost = true;

        }
        private static void B_next_Click(object sender, EventArgs args, Visual owner, Form form, List<Tuple<CheckBox, CustomProperty>> choices)
        {
            form.Controls.Clear();
            var app = owner.Document.App;
            var group = new GroupBox();
            group.Text = "Select Visuals";
            group.Width = 360;
            group.Height = 200;
            group.Location = new Point(10, 10);
            var panel = new Panel();
            panel.AutoScroll = true;
            panel.Width = 340;
            panel.Height = 170;
            panel.Location = new Point(10, 20);
            var label = new Label();
            label.Text = "Select Visuals: Individually select, or select with selection window. This function will find all components in the selection with the matching Procedures, and ask for confirmation for each.";
            label.Width = 200;
            label.Height = 120;
            panel.Controls.Add(label);

            var cb_includeChildren = new CheckBox();
            cb_includeChildren.Width = 150;
            cb_includeChildren.Text = "Search Children?";
            cb_includeChildren.Location = new Point(label.Left, label.Bottom + 5);
            panel.Controls.Add(cb_includeChildren);

            var scene = owner.Document.Scene;

            var b_cancel = new Button();
            b_cancel.Text = "Cancel";
            b_cancel.Location = new Point(group.Left, group.Bottom + 5);
            b_cancel.Click += (s, e) => { form.Dispose(); app.Redraw(); };
            form.Controls.Add(b_cancel);

            var b_next = new Button();
            b_next.Text = "Next";
            b_next.Location = new Point((group.Right - b_next.Width), group.Bottom + 5);
            b_next.Click += (s, e) => B_next_Click1(s, e, owner, form, choices, cb_includeChildren);
            form.Controls.Add(b_next);

            group.Controls.Add(panel);
            form.Controls.Add(group);
            form.Refresh();

        }
        private static void B_next_Click1(object sender, EventArgs args, Visual owner, Form form, List<Tuple<CheckBox, CustomProperty>> choices, CheckBox cb_includeChildren)
        {
            var app = owner.Document.App;
            form.Controls.Clear();

            var selectedControllers = GetSelectedControllers(owner, choices, cb_includeChildren.Checked);

            app.ClearSelection();

            HighlightVisuals(selectedControllers, Color.Magenta);


            var group = new GroupBox();
            group.Text = "Select Visuals";
            group.Width = 360;
            group.Height = 200;
            group.Location = new Point(10, 10);
            var panel = new Panel();
            panel.AutoScroll = true;
            panel.Width = 340;
            panel.Height = 170;
            panel.Location = new Point(10, 20);
            var label = new Label();
            label.Text = "Found [" + selectedControllers.Count + "] Controllers with the selected Procedures. Click [Apply All] to update all selected, or [Next] to examine each individual controller.";
            label.Width = 300;
            label.Height = 150;
            panel.Controls.Add(label);

            var scene = owner.Document.Scene;

            var selectedcontroller = new ScriptingObject();
            selectedcontroller.Add("Visual", null);
            selectedcontroller.Add("Index", 0);

            var b_cancel = new Button();
            b_cancel.Text = "Finish";
            b_cancel.Location = new Point(group.Left, group.Bottom + 5);
            b_cancel.Click += (s, e) => { form.Dispose(); app.Redraw(); };
            form.Controls.Add(b_cancel);

            var b_applyall = new Button();
            b_applyall.Text = "Apply All";
            b_applyall.Location = new Point(b_cancel.Right, group.Bottom + 5);
            b_applyall.Click += (s, e) => b_applyall_Click(s, e, owner, form, choices, selectedControllers);
            form.Controls.Add(b_applyall);

            var b_apply = new Button();
            var b_next = new Button();
            b_next.Text = "Next";
            b_next.Location = new Point((group.Right - b_next.Width), group.Bottom + 5);
            b_next.Click += (s, e) => B_next_Click2(s, e, owner, form, selectedControllers, selectedcontroller, b_apply);
            form.Controls.Add(b_next);


            b_apply.Text = "Apply";
            b_apply.Enabled = false;
            b_apply.Location = new Point(b_next.Left - b_apply.Width, group.Bottom + 5);
            b_apply.Click += (s, e) => b_apply_Click(s, e, owner, form, choices, selectedcontroller);
            form.Controls.Add(b_apply);


            group.Controls.Add(panel);
            form.Controls.Add(group);
            form.Refresh();

        }
        private static void b_applyall_Click(object sender, EventArgs args, Visual owner, Form form, List<Tuple<CheckBox, CustomProperty>> choices, List<Visual> selectedControllers)
        {
            var app = owner.Document.App;
            foreach (var ch in choices)
            {
                var cb = ch.Item1;
                if (cb.Checked)
                {
                    var name = cb.Text;
                    foreach (var v in selectedControllers)
                    {
                        CopyProcedure(owner, name, v, name);
                    }
                }
            }
            form.Dispose();
            HighlightVisuals(selectedControllers, Color.Lime);
            app.Redraw();
        }
        private static void B_next_Click2(object sender, EventArgs args, Visual owner, Form form, List<Visual> selectedControllers, ScriptingObject selectedcontroller, Button b_apply)
        {
            var app = owner.Document.App;
            int c = selectedControllers.Count;
            if (c < 1) { return; }
            var index = (int)((int)selectedcontroller["Index"] % c);
            var controller = selectedControllers[index];
            selectedcontroller["Visual"] = controller;
            selectedcontroller["Index"] = index + 1;

            app.ViewTool.PositionCamera(owner.Document, controller.TopWorldFace.WorldLocation + new Vector3(-3f, 3f, -3f), controller.WorldLocation, 0.7);
            var list = new List<Visual>();
            list.Add(controller);
            HighlightVisuals(list, Color.Magenta);

            b_apply.Enabled = true;
        }
        private static void b_apply_Click(object sender, EventArgs args, Visual owner, Form form, List<Tuple<CheckBox, CustomProperty>> choices, ScriptingObject selectedcontroller)
        {
            var controller = selectedcontroller["Visual"] as Visual;
            foreach (var ch in choices)
            {
                var cb = ch.Item1;
                if (cb.Checked)
                {
                    var name = cb.Text;
                    CopyProcedure(owner, name, controller, name);
                }
            }
            var list = new List<Visual>();
            list.Add(controller);
            HighlightVisuals(list, Color.Lime);
        }
        private static List<Visual> GetSelectedControllers(Visual sender, List<Tuple<CheckBox, CustomProperty>> choices, bool searchhChildren)
        {
            var app = sender.Document.App;
            var _script = sender.Script;
            var sel = app.Selection;
            var allSel = new List<Visual>();
            foreach (var s in sel)
            {
                allSel.Add(s);
                if (searchhChildren)
                {
                    foreach (var c in s.Descendants)
                    {
                        allSel.Add(c);
                    }
                }

            }
            var controllers = new List<Visual>();


            foreach (var v in allSel)
            {

                var isMatch = false;

                var vScript = v.Script;

                if (_script != vScript) { continue; }

                foreach (var ch in choices)
                {
                    var cb = ch.Item1;
                    if (cb.Checked)
                    {
                        isMatch = true;
                        var name = cb.Text;
                        if (!v.HasCustomProperty(name))
                        {
                            isMatch = false;
                            break;
                        }
                    }
                }
                if (isMatch)
                {
                    controllers.Add(v);
                }
            }

            controllers.Remove(sender);
            return controllers;
        }
        private static List<CustomProperty> GetProcedures(Visual visual)
        {
            return visual.CustomProperties.ToList<CustomProperty>().Where((a) => a.Type == typeof(Procedure)).ToList<CustomProperty>();
        }
        public static void CopyProcedure(Visual fromVisual, String fromName, Visual toVisual, String toName)
        {
            var fp = fromVisual.FindCustomProperty(toName);
            var tp = toVisual.FindCustomProperty(toName);
            if (fp == null || tp == null) { return; }
            var proc = fp.Value as Procedure;

            var newProc = proc.Clone() as Procedure;
            newProc.Visual = toVisual;
            newProc.ParameterFormat = proc.ParameterFormat;
            newProc.Name = proc.Name;
            tp.Value = newProc;
            tp.PreserveAllUpdates = true;
            toVisual.PropertiesUpdated(toName);
            //var desc = tp.Description;
            //toVisual.AddSimpleProperty(toName, newProc, desc);
        }
        #endregion
        #endregion

        #region ScriptingObject Utils
        public static void AddUniqueToScriptingObject(String key, Object value, ScriptingObject scriptingObject)
        {
            if (!scriptingObject.ContainsKey(key))
            {
                scriptingObject.Add(key, value);
            }
        }
        public static T GetValueFromScriptingObject<T>(String key, ScriptingObject scriptingObject)
        {
            if (scriptingObject.ContainsKey(key))
            {
                var value = scriptingObject[key];
                return (T)Convert.ChangeType(value, typeof(T));
            }
            return default(T);
        }
        #endregion

        /// <summary>
        /// Set the Visible property of the given visual, and all of its descendants
        /// </summary>
        /// <param name="visual"></param>
        /// <param name="value"></param>
        public static void SetVisibleDeep(Visual visual, bool value)
        {
            if (visual.HasProperty("Visible"))
            {
                visual["Visible"] = value;
            }
            foreach (Visual vis in visual.FilteredDescendants((v) => v.HasProperty("Visible")))
            {
                vis["Visible"] = value;
            }
        }

        #region Connectors
        /// <summary>
        /// Find existing connector on parent by name, create new connector if it does not exist.
        /// Connector will be centered at the given face center + offset.
        /// Connector width will be along the axis described by the width Vector3, and will be of the resultant length of the width Vector3
        /// </summary>
        /// <param name="parent"></param>
        /// <param name="name"></param>
        /// <param name="face"></param>
        /// <param name="width"></param>
        /// <param name="offset"></param>
        /// <returns></returns>
        public static Connector FindCreateConnector(Visual parent, String name, VisualLocation face, Vector3 width, Vector3 offset)
        {
            var con = parent.FindCreateConnector(name);
            var loc = parent.TransformFromWorld(face.Visual.TransformToWorld(face.Point));
            var normal = face.Normal;
            var min = Vector3.Multiply(width, -0.5f);
            var max = Vector3.Multiply(width, 0.5f);
            var start = (loc + offset) + min;
            var end = (loc + offset) + max;

            if (con.AutoConfigure)
            {
                con.Normal = normal;
                con.Start = start;
                con.End = end;
            }

            return con;
        }

        /// <summary>
        /// Connect two connectors.
        /// </summary>
        /// <param name="visualA"></param>
        /// <param name="connectorNameA"></param>
        /// <param name="visualB"></param>
        /// <param name="connectorNameB"></param>
        public static void Connect(Visual visualA, String connectorNameA, Visual visualB, String connectorNameB)
        {
            var conA = visualA.FindConnector(connectorNameA);
            var conB = visualB.FindConnector(connectorNameB);
            conA.ConnectTo(conB, false);
        }

        /// <summary>
        /// Connect two connectors.
        /// </summary>
        /// <param name="visualA"></param>
        /// <param name="connectorNameA"></param>
        /// <param name="visualB"></param>
        /// <param name="connectorNameB"></param>
        /// <param name="align"></param>
        public static void Connect(Visual visualA, String connectorNameA, Visual visualB, String connectorNameB, bool align)
        {
            var conA = visualA.FindConnector(connectorNameA);
            var conB = visualB.FindConnector(connectorNameB);
            conA.ConnectTo(conB, align);
        }

        /// <summary>
        /// Connect two connectors.
        /// </summary>
        /// <param name="visualA"></param>
        /// <param name="connectorNameA"></param>
        /// <param name="visualB"></param>
        /// <param name="connectorNameB"></param>
        /// <param name="align"></param>
        /// <param name="allowMultiple"></param>
        public static void Connect(Visual visualA, String connectorNameA, Visual visualB, String connectorNameB, bool align, bool allowMultiple)
        {
            var conA = visualA.FindConnector(connectorNameA);
            var conB = visualB.FindConnector(connectorNameB);
            conA.ConnectTo(conB, align, allowMultiple);
        }

        /// <summary>
        /// Connect two connectors.
        /// </summary>
        /// <param name="visualA"></param>
        /// <param name="connectorNameA"></param>
        /// <param name="visualB"></param>
        /// <param name="connectorNameB"></param>
        /// <param name="align"></param>
        /// <param name="allowMultiple"></param>
        /// <param name="centerSnap"></param>
        public static void Connect(Visual visualA, String connectorNameA, Visual visualB, String connectorNameB, bool align, bool allowMultiple, bool centerSnap)
        {
            var conA = visualA.FindConnector(connectorNameA);
            var conB = visualB.FindConnector(connectorNameB);
            conA.ConnectTo(conB, align, allowMultiple, centerSnap);
        }

        /// <summary>
        /// Disable all Connectors on given visual. Does not disconnect any current connections.
        /// </summary>
        /// <param name="visual"></param>
        public static void DisableConnectors(Visual visual)
        {
            foreach (Connector con in visual.AllConnectors)
            {
                con.AutoConnect = false;
                con.ControlPointEnabled = false;
            }
        }

        #endregion

        /// <summary>
        /// Find existing TextVisual by name on parent, create a new TextVisual if none exists
        /// Orient, align, and resize to the given face
        /// Sets the text value to the given text arg
        /// </summary>
        /// <param name="parent"></param>
        /// <param name="name"></param>
        /// <param name="text"></param>
        /// <param name="face"></param>
        /// <returns></returns>
        public static TextVisual FindCreateLabel(Visual parent, String name, String text, VisualLocation face)
        {

            TextVisual label = null;

            var _label = parent.FindImmediateChild(name);
            if (_label != null && _label.GetType() == typeof(TextVisual))
            {
                label = _label as TextVisual;
            }
            else
            {
                label = document.CreateVisual<TextVisual>();
                label.Name = name;
                label.Type = "TextLabel";
                label.VerticalAlign = VerticalAlign.Center;
                label.CastsShadow = false;
                label.SelectParentWhenPicked = true;
                label.Reparent(parent);
            }

            label.Text = text;

            var faceRight = face.Normal;

            var inverted = vector(-Math.Abs(faceRight.X), -Math.Abs(faceRight.Y), -Math.Abs(faceRight.Z)) + vector(-1, -1, -1);
            var box = parent.MeshBoundingBox.Size;

            var x = faceRight.Y - faceRight.Z;
            var y = (float)0;
            var z = faceRight.X;

            var forward = vector(x, y, z);
            var m = Util.VectorToRotationRight(forward, faceRight);

            var sx = (Math.Abs(x) * box.X) + (Math.Abs(z) * box.Z);
            var sz = (Math.Abs(x) * box.Z) + (Math.Abs(z) * box.Y);
            var l = text.Length;

            var ratio = (sx / l) * 1.5;
            if (sz != 0.0 && ratio > sz)
            {
                ratio = sz;
            }

            label.LineHeight = ratio;
            label.Matrix = m;
            label.Location = face.Point;

            return label;
        }

        #region Highlighting Visuals
        public static void HighlightVisuals(Visual visual, Color color)
        {
            var l = new List<ObjectAndColor>();
            l.Add(new ObjectAndColor(visual, color));
            app.BuilderTool.Preview(l);
            app.Redraw();
        }
        public static void HighlightVisuals(List<Visual> visuals, Color color)
        {
            var l = new List<ObjectAndColor>();
            foreach (var v in visuals)
            {
                l.Add(new ObjectAndColor(v, color));
            }
            app.BuilderTool.Preview(l);
            app.Redraw();
        }
        public static void HighlightVisuals(VisualList visuals, Color color)
        {
            var l = new List<ObjectAndColor>();
            foreach (var v in visuals.Visuals)
            {
                l.Add(new ObjectAndColor(v, color));
            }
            app.BuilderTool.Preview(l);
            app.Redraw();
        }
        public static void HighlightVisuals(List<ObjectAndColor> registry)
        {
            app.BuilderTool.Preview(registry);
        }
        public static void HighlightVisuals()
        {
            var pr = FindCreateHighlightRegistry();
            app.BuilderTool.Preview(pr);
        }


        /// <summary>
        /// Find existing or create a new HighlightRegistry (CustomProperty of Scene, name=_HighlightRegistry, Type=List<ObjectAndColor>)
        /// Used when multiple components may want to highlight visuals in the model simultaneously
        /// Add highlights to the registry using AddToHighlightRegistry
        /// Highlight the registry using HighlightVisuals()
        /// </summary>
        /// <returns></returns>
        public static List<ObjectAndColor> FindCreateHighlightRegistry()
        {
            var pr = document.Scene.FindCustomProperty("_HighlightRegistry");
            if (pr == null)
            {
                pr = document.Scene.AddTemporaryProperty("_HighlightRegistry", new List<ObjectAndColor>(), "");
            }
            return pr.Value as List<ObjectAndColor>;
        }

        /// <summary>
        /// Create/Clear the Scene-level HighlightRegistry
        /// </summary>
        public static void InitializeHighlightRegistry()
        {
            document.Scene.AddTemporaryProperty("_HighlightRegistry", new List<ObjectAndColor>(), "");
        }
        public static void AddToHighlightRegistry(Visual visual, Color color)
        {
            var pr = FindCreateHighlightRegistry();
            var existing = pr.FindAll((o) => o.Object == visual);
            RemoveFromHighlightRegistry(visual);
            pr.Add(new ObjectAndColor(visual, color));
        }
        public static void AddToHighlightRegistry(List<Visual> visuals, Color color)
        {
            var pr = FindCreateHighlightRegistry();
            foreach (var v in visuals)
            {
                var existing = pr.FindAll((o) => o.Object == v);
                RemoveFromHighlightRegistry(v);
                pr.Add(new ObjectAndColor(v, color));
            }
        }
        public static void AddToHighlightRegistry(VisualList visuals, Color color)
        {
            var pr = FindCreateHighlightRegistry();
            foreach (var v in visuals.Visuals)
            {
                var existing = pr.FindAll((o) => o.Object == v);
                RemoveFromHighlightRegistry(v);
                pr.Add(new ObjectAndColor(v, color));
            }
        }
        public static void RemoveFromHighlightRegistry(Visual visual)
        {
            var pr = FindCreateHighlightRegistry();
            var existing = pr.FindAll((o) => o.Object == visual);
            foreach (var item in existing)
            {
                pr.Remove(item);
            }

        }
        #endregion


        /// <summary>
        /// Find/Create Child Visual of the given type and name.
        /// If the child by name already exists, but is the wrong type, the existing child will be deleted,
        /// and replaced by a new child of the correct type.
        /// </summary>
        /// <typeparam name="T">Type of Visual</typeparam>
        /// <param name="parent"></param>
        /// <param name="name"></param>
        /// <returns></returns>
        public static T Child<T>(Visual parent, String name)
        {
            var child = parent.FindImmediateChild(name);
            if (child != null && !child.IsDeleted() && child.GetType() != typeof(T))
            {
                document.DestroyVisual(child);
                child = null;
            }
            if (child == null || child.IsDeleted())
            {
                child = document.CreateVisual(typeof(T).Name);
                child.Name = name;
                child.Reparent(parent);
            }
            return (T)Convert.ChangeType(child, typeof(T));
        }

        /// <summary>
        /// Reparent all of the children of the given parent, to the newParent.
        /// </summary>
        /// <param name="parent"></param>
        /// <param name="newParent"></param>
        public static void ReparentAllChildren(Visual parent, Visual newParent)
        {
            var children = parent.ChildrenAsList();
            while (children.Count > 0)
            {
                var child = children[0];
                children.Remove(child);
                child.Reparent(newParent);
            }
        }

        /// <summary>
        /// Reparent all of the children of each parent in the list of parents, to the newParent.
        /// </summary>
        /// <param name="parents"></param>
        /// <param name="newParent"></param>
        public static void ReparentAllChildren(VisualList parents, Visual newParent)
        {
            parents.RemoveNulls();
            foreach (var parent in parents.Visuals)
            {
                ReparentAllChildren(parent, newParent);
            }
        }

        /// <summary>
        /// Set a Property/CustomProperty of the given propertyName to the given value,
        /// on all Visuals in the given visualList, if they have the named property.
        /// </summary>
        /// <param name="visualList"></param>
        /// <param name="propertyName"></param>
        /// <param name="value"></param>
        public static void SetPropertyOnVisuals(VisualList visualList, String propertyName, Object value)
        {
            visualList.RemoveNulls();

            foreach (var v in visualList.Visuals)
            {
                if (v.HasCustomProperty(propertyName))
                {
                    v.SetCustomPropertyValue(propertyName, value);
                }
                else if (v.HasProperty(propertyName))
                {
                    v[propertyName] = value;
                }
            }
        }

        /// <summary>
        /// Set a Property/CustomProperty of the given propertyName to the given value,
        /// on all Visuals in the given listVisuals, if they have the named property.
        /// </summary>
        /// <param name="listVisuals"></param>
        /// <param name="propertyName"></param>
        /// <param name="value"></param>
        public static void SetPropertyOnVisuals(List<Visual> listVisuals, String propertyName, Object value)
        {

            foreach (var v in listVisuals)
            {
                if (v.HasCustomProperty(propertyName))
                {
                    v.SetCustomPropertyValue(propertyName, value);
                }
                else if (v.HasProperty(propertyName))
                {
                    v[propertyName] = value;
                }
            }
        }


        /// <summary>
        /// Returns true if given Obj type is derived from the given Type
        /// </summary>
        /// <param name="obj"></param>
        /// <param name="type"></param>
        /// <returns></returns>
        public static bool IsA(Object obj, Type type)
        {
            var objType = obj.GetType();
            return type.IsAssignableFrom(objType);
        }


        /// <summary>
        /// Returns true if selection is exactly the given target visual
        /// </summary>
        /// <param name="target"></param>
        /// <returns></returns>
        public static bool SelectionIs(Visual target)
        {
            return app.Selection.Contains(target) && app.Selection.Count == 1;
        }

        /// <summary>
        /// Returns true if selection is exactly one of the given target visuals
        /// </summary>
        /// <param name="targets"></param>
        /// <returns></returns>
        public static bool SelectionIs(List<Visual> targets)
        {
            foreach (Visual t in targets)
            {
                if (app.Selection.Contains(t) && app.Selection.Count == 1)
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>
        /// Returns the BBox of visual, in the space of target
        /// </summary>
        /// <param name="visual">Visual to get the BBox of</param>
        /// <param name="target">Context Visual</param>
        /// <returns></returns>
        public static BBox BoundsOf(Visual visual, Visual target)
        {
            var m = visual.WorldMatrix * Matrix.Invert(target.WorldMatrix);
            var vb = visual.BoundingBox;
            var fb = BBox.Transform(vb, m);
            return fb;
        }


        /// <summary>
        /// Returns the Vector3 midpoint between points a and b. mid is a multiplier for the percent distance along the line between a and b. mid = 0.5 will return the exact midpoint.
        /// </summary>
        /// <param name="a"></param>
        /// <param name="b"></param>
        /// <param name="mid"></param>
        /// <returns></returns>
        public static Vector3 Vector3MidPoint(Vector3 a, Vector3 b, double mid)
        {
            return a + Vector3.Multiply(b - a, (float)mid);
        }

        #region Sorting

        public class SortByVector : IComparer
        {
            private Vector3 dir;
            private Visual target;

            /// <summary>
            /// Sort the ArryList of Visuals according to their location relative to the given targetVisual, in the direction of the Vector3 direction
            /// </summary>
            /// <param name="visualTarget">Sort locations relative to this Visual</param>
            /// <param name="direction">Sort in the direction of this Vector3</param>
            public SortByVector(Visual visualTarget, Vector3 direction)
            {
                dir = direction;
                target = visualTarget;
            }
            int IComparer.Compare(Object a, Object b)
            {
                var visA = a as Visual;
                var visB = b as Visual;

                var vA = target.TransformFromWorld(visA.WorldLocation);
                var vB = target.TransformFromWorld(visB.WorldLocation);

                var distA = Vector3.Dot(dir, vA);
                var distB = Vector3.Dot(dir, vB);

                return distA > distB ? 1 : distA < distB ? -1 : 0;
            }

        }


        #endregion

        #region Math Functions

        /// <summary>
        /// Returns the Hypotenuse of a 
        /// Right Triangle, given the
        /// lengths of side a and side b
        /// </summary>
        /// <param name="sideA"></param>
        /// <param name="sideB"></param>
        /// <returns></returns>
        public static double GetHypotenuse(double sideA, double sideB)
        {
            return Math.Sqrt((sideA * sideA) + (sideB * sideB));
        }

        /// <summary>
        /// returns the adjacent side of a right triangle, given the hypotenuse and the angle
        /// </summary>
        /// <param name="hypotenuse"></param>
        /// <param name="angle"></param>
        /// <returns></returns>
        public static double GetAdjacentHyp(double hypotenuse, double angle)
        {
            return Math.Sin(Util.Radians(angle)) * hypotenuse;
        }

        /// <summary>
        /// returns the opposite side of a right triangle, given the hypotenuse and the angle
        /// </summary>
        /// <param name="hypotenuse"></param>
        /// <param name="angle"></param>
        /// <returns></returns>
        public static double GetOppositeHyp(double hypotenuse, double angle)
        {
            return Math.Cos(Util.Radians(angle)) * hypotenuse;
        }

        /// <summary>
        /// returns the adjacent side of a right triangle, given the opposite and the angle
        /// </summary>
        /// <param name="opposite"></param>
        /// <param name="angle"></param>
        /// <returns></returns>
        public static double GetAdjacentOpp(double opposite, double angle)
        {
            return opposite / Math.Tan(Util.Radians(angle));
        }

        /// <summary>
        /// returns the opposite side of a right triangle, given the adjacent and the angle
        /// </summary>
        /// <param name="adjacent"></param>
        /// <param name="angle"></param>
        /// <returns></returns>
        public static double GetOppositeAdj(double adjacent, double angle)
        {
            return Math.Tan(Util.Radians(angle)) * adjacent;
        }

        /// <summary>
        /// returns the tangent angle of a right triangle, given the sides
        /// </summary>
        /// <param name="opposite"></param>
        /// <param name="adjacent"></param>
        /// <returns></returns>
        public static double GetTangentAngle(double opposite, double adjacent)
        {
            return Util.Degrees(Math.Atan(opposite / adjacent));
        }

        /// <summary>
        /// returns the arc length, given the radius and angle
        /// </summary>
        /// <param name="radius"></param>
        /// <param name="angle"></param>
        /// <returns></returns>
        public static double GetArcLength(double radius, double angle)
        {
            return (GetCircumference(radius) / 360) * angle;
        }


        /// <summary>
        /// Returns the angle of af an arc, given the radius and the length of the arc.
        /// </summary>
        /// <param name="radius"></param>
        /// <param name="arcLength"></param>
        /// <returns></returns>
        public static double GetArcAngle(double radius, double arcLength)
        {
            return arcLength / (GetCircumference(radius) / 360);
        }

        /// <summary>
        /// Returns the circumference of a circle, given the radius.
        /// </summary>
        /// <param name="radius"></param>
        /// <returns></returns>
        public static double GetCircumference(double radius)
        {
            return Math.PI * radius * 2;
        }

        /// <summary>
        /// returns the chord length of helical arc, given the radius, angle, and pitch
        /// </summary>
        /// <param name="radius"></param>
        /// <param name="angle"></param>
        /// <param name="pitch"></param>
        /// <returns></returns>
        public static double GetChordLength(double radius, double angle, double pitch)
        {
            var adjacent = ((radius * Math.Sin(Util.Radians(angle / 2))) * 2);
            var opposite = ((angle / 360) * pitch);
            return Math.Sqrt((adjacent * adjacent) + (opposite * opposite));
        }

        /// <summary>
        /// Returns the central angle of the given chord, on an arc of the given radius.
        /// </summary>
        /// <param name="radius"></param>
        /// <param name="chord"></param>
        /// <returns></returns>
        public static double GetAngleFromChord(double radius, double chord)
        {
            return Util.Degrees(Math.Asin((chord / 2) / radius)) * 2;
        }

        public static double TransformArcLength(double length, double fromRadius, double toRadius)
        {
            var angle = GetArcAngle(fromRadius, length);
            return GetArcLength(toRadius, angle);
        }

        /// <summary>
        /// Returns a List<Vector2> of intersections found between the given circle and line segment.
        /// Vector2 components will have nan values, where there is no intersection found.
        /// </summary>
        /// <param name="center"></param>
        /// <param name="radius"></param>
        /// <param name="point1"></param>
        /// <param name="point2"></param>
        /// <returns></returns>
        public static List<Vector2> GetLineCircleIntersections(Vector2 center, double radius, Vector2 point1, Vector2 point2)
        {
            Vector2 intersection1;
            Vector2 intersection2;
            float dx, dy, A, B, C, det, t;
            var cx = center.X;
            var cy = center.Y;

            dx = point2.X - point1.X;
            dy = point2.Y - point1.Y;

            A = dx * dx + dy * dy;
            B = 2 * (dx * (point1.X - cx) + dy * (point1.Y - cy));
            C = (point1.X - cx) * (point1.X - cx) + (point1.Y - cy) * (point1.Y - cy) - (float)radius * (float)radius;

            det = B * B - 4 * A * C;
            if ((A <= 0.0000001) || (det < 0))
            {
                // No real solutions.
                intersection1 = new Vector2(float.NaN, float.NaN);
                intersection2 = new Vector2(float.NaN, float.NaN);
            }
            else if (det == 0)
            {
                // One solution.
                t = -B / (2 * A);
                intersection1 = new Vector2(point1.X + t * dx, point1.Y + t * dy);
                intersection2 = new Vector2(float.NaN, float.NaN);
            }
            else
            {
                // Two solutions.
                t = (float)((-B + Math.Sqrt(det)) / (2 * A));
                intersection1 = new Vector2(point1.X + t * dx, point1.Y + t * dy);
                t = (float)((-B - Math.Sqrt(det)) / (2 * A));
                intersection2 = new Vector2(point1.X + t * dx, point1.Y + t * dy);
            }
            return new List<Vector2>() { intersection1, intersection2 };
        }

        public static List<Vector2> GetCircleCircleIntersections(Vector2 c1, double r1, Vector2 c2, double r2)
        {
            Vector2 intersection1;
            Vector2 intersection2;
            var cx1 = c1.X;
            var cy1 = c1.Y;
            var cx2 = c2.X;
            var cy2 = c2.Y;
            // Find the distance between the centers.
            float dx = cx1 - cx2;
            float dy = cy1 - cy2;
            double dist = Math.Sqrt(dx * dx + dy * dy);

            // See how many solutions there are.
            if (dist > r1 + r2)
            {
                // No solutions, the circles are too far apart.
                intersection1 = new Vector2(float.NaN, float.NaN);
                intersection2 = new Vector2(float.NaN, float.NaN);
            }
            else if (dist < Math.Abs(r1 - r2))
            {
                // No solutions, one circle contains the other.
                intersection1 = new Vector2(float.NaN, float.NaN);
                intersection2 = new Vector2(float.NaN, float.NaN);
            }
            else if ((dist == 0) && (r1 == r2))
            {
                // No solutions, the circles coincide.
                intersection1 = new Vector2(float.NaN, float.NaN);
                intersection2 = new Vector2(float.NaN, float.NaN);
            }
            else
            {
                // Find a and h.
                double a = (r1 * r1 -
                    r2 * r2 + dist * dist) / (2 * dist);
                double h = Math.Sqrt(r1 * r1 - a * a);

                // Find P2.
                double cx3 = cx1 + a * (cx2 - cx1) / dist;
                double cy3 = cy1 + a * (cy2 - cy1) / dist;

                // Get the points P3.
                intersection1 = new Vector2(
                    (float)(cx3 + h * (cy2 - cy1) / dist),
                    (float)(cy3 - h * (cx2 - cx1) / dist));
                intersection2 = new Vector2(
                    (float)(cx3 - h * (cy2 - cy1) / dist),
                    (float)(cy3 + h * (cx2 - cx1) / dist));

                //intersection1 = new Vector2(
                //    (float)(cx2 + h * (cy2 - cy1) / dist),
                //    (float)(cy2 - h * (cx2 - cx1) / dist));
                //intersection2 = new Vector2(
                //    (float)(cx2 - h * (cy2 - cy1) / dist),
                //    (float)(cy2 + h * (cx2 - cx1) / dist));
            }
            return new List<Vector2>() { intersection1, intersection2 };
        }

        /// <summary>
        /// Multiplies each unit of the two vectors, and returns a Vector3 of unit products
        /// </summary>
        /// <param name="left"></param>
        /// <param name="right"></param>
        /// <returns>Vector3</returns>
        public static Vector3 Vector3UnitMultiply(Vector3 left, Vector3 right)
        {
            return vector(left.X * right.X, left.Y * right.Y, left.Z * right.Z);
        }

        #endregion

        #region Animation Utilities

        /// <summary>
        /// Transforms the give location (RelativeLocation) to the given visual's Initial space.
        /// Use this to create relative Vector3 targets for MoveTo commands.
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="location">RelativeLocation</param>
        /// <returns></returns>
        public static Vector3 TransformToInitial(Visual sender, Vector3 location)
        {
            var initialWorld = sender.InitialMatrix * sender.Parent.ObjectToWorldMatrix();

            return Vector3.TransformCoordinate(location, Matrix.Invert(initialWorld));
        }

        /// <summary>
        /// Returns the Vector3 rotation of the given Matrix, in Radians.
        /// </summary>
        /// <param name="m"></param>
        /// <returns></returns>
        public static Vector3 RotationOf(Matrix m)
        {
            return Util.DecomposeRollPitchYawZXYMatrix(m);
        }

        /// <summary>
        /// Blocks until the given load center has reached or exceeded the given position along the given conveyor.
        /// </summary>
        /// <param name="conveyor">Conveyor that is simulating the load</param>
        /// <param name="load">Load Visual</param>
        /// <param name="position">Target Position along conveyor center</param>
        /// <returns></returns>
        public static IEnumerable WaitForLoadTravel(ConveyorVisual conveyor, Visual load, double position)
        {
            var l = conveyor.TrackingPositionFor(load);
            var d = position - l;
            var cd = conveyor.Motor.DistanceTravelled;
            var t = cd + d;
            var sign = conveyor.IsMotorForwards ? 1.0 : -1.0;

            var ch = conveyor.OpenMessageChannel("OnNotifyDistance");
            var res = new Result<Object>();

            var i = 0;
            while (d * sign > 0.002 && i < 20)
            {
                conveyor.AddDistanceNotifier(t, load);

                yield return Wait.ForRead<Object>(ch, res);

                var message = res.Value as ScriptingObject;

                var info = message["info"] as NotifyDistanceInfo;
                var visual = info.Visual;

                if (visual == load)
                {
                    d = position - conveyor.TrackingPositionFor(load);
                    cd = conveyor.Motor.DistanceTravelled;
                    t = cd + d;
                }
                i++;
            }
            ch.Close();
            if (i == 20)
            {
                throw new Exception("ComponentUtils.WaitForLoadTravel", new Exception("Exceeded maximum number of NotifyDistance attempts"));
            }
        }

        public static IEnumerable AnimateToTarget(Visual sender, Object visual, Object target, Object rate)
        {
            var vis = GetVisual(visual);
            var frame = GetFrameOf(target);
            var offset = GetOffset(visual);
            frame.Origin += offset;
            var spd = GetSpeedProfile(vis, frame, rate);
            yield return AnimateToTargetSpeedProfile(vis, frame, spd);
        }
        public static IEnumerable AnimateToTargetRelative(Visual sender, Object visual, Object target, Object rate)
        {
            var vis = GetVisual(visual);
            var parent = vis.Parent;
            var frame = GetFrameOf(target);
            var offset = GetOffset(visual);
            frame.Origin += offset;
            var localLoc = parent.TransformFromWorld(frame.Origin);
            var spd = GetSpeedProfile(vis, frame, rate);
            yield return AnimateToTargetSpeedProfile(vis, parent, localLoc, spd);
        }
        public static IEnumerable AnimateToTargetRelativeX(Visual sender, Object visual, Object target, Object rate)
        {
            var vis = GetVisual(visual);
            var parent = vis.Parent;
            var frame = GetFrameOf(target);
            var offset = vis.TransformToWorldNormal(GetOffset(visual));

            var localOffset = parent.TransformFromWorldNormal(offset);
            var localLoc = parent.TransformFromWorld(frame.Origin);

            localLoc = localLoc + localOffset;

            localLoc.Y = (float)vis.LocationY;
            localLoc.Z = (float)vis.LocationZ;
            var spd = GetSpeedProfile(vis, frame, rate);
            yield return AnimateToTargetSpeedProfile(vis, parent, localLoc, spd);
        }
        public static IEnumerable AnimateToTargetRelativeY(Visual sender, Object visual, Object target, Object rate)
        {
            var vis = GetVisual(visual);
            var parent = vis.Parent;
            var frame = GetFrameOf(target);
            var offset = vis.TransformToWorldNormal(GetOffset(visual));

            var localOffset = parent.TransformFromWorldNormal(offset);
            var localLoc = parent.TransformFromWorld(frame.Origin);

            localLoc = localLoc + localOffset;
            localLoc.Y = (float)vis.LocationX;
            localLoc.Z = (float)vis.LocationZ;
            var spd = GetSpeedProfile(vis, frame, rate);
            yield return AnimateToTargetSpeedProfile(vis, parent, localLoc, spd);
        }
        public static IEnumerable AnimateToTargetRelativeZ(Visual sender, Object visual, Object target, Object rate)
        {
            var vis = GetVisual(visual);
            var parent = vis.Parent;
            var frame = GetFrameOf(target);
            var offset = vis.TransformToWorldNormal(GetOffset(visual));

            var localOffset = parent.TransformFromWorldNormal(offset);
            var localLoc = parent.TransformFromWorld(frame.Origin);

            localLoc = localLoc + localOffset;
            localLoc.Y = (float)vis.LocationY;
            localLoc.X = (float)vis.LocationX;
            var spd = GetSpeedProfile(vis, frame, rate);
            yield return AnimateToTargetSpeedProfile(vis, parent, localLoc, spd);
        }

        public static IEnumerable AnimateToTargetSpeedProfile(Visual sender, Matrix target, SpeedProfile speedProfile)
        {
            if (speedProfile.MaxSpeed <= 0.0)
            {
                sender.WorldMatrix = target;
                yield break;
            }
            sender.MoveTo(target, speedProfile);
            yield return sender.WaitForMove();
        }
        public static IEnumerable AnimateToTargetSpeedProfile(Visual sender, Visual parent, Vector3 target, SpeedProfile speedProfile)
        {
            if (speedProfile.MaxSpeed <= 0.0)
            {
                sender.Location = target;
                yield break;
            }
            sender.MoveTo(parent, target, speedProfile);
            yield return sender.WaitForMove();
        }
        public static Vector3 LocationOf(Matrix m)
        {
            return Vector3.TransformCoordinate(Vector3.Empty, m);
        }
        public static Visual GetVisual(Object vis)
        {
            if (IsA(vis, typeof(Visual))) { return vis as Visual; }
            else if (IsA(vis, typeof(VisualLocation)))
            {
                var vl = vis as VisualLocation;
                return vl.Visual;
            }
            return null;
        }
        public static Matrix GetFrameOf(Object target)
        {

            var loc = vector(0, 0, 0);
            var rot = vector(0, 0, 0);
            Visual tVisual = null;

            if (IsA(target, typeof(Visual)))
            {
                tVisual = target as Visual;
                return tVisual.WorldMatrix;
            }
            else if (IsA(target, typeof(VisualLocation)))
            {
                var tVloc = target as VisualLocation;
                tVisual = tVloc.Visual;
                loc = tVloc.WorldLocation;
                rot = tVisual.WorldRotation;
            }
            else if (IsA(target, typeof(Vector3)))
            {
                loc = (Vector3)target;
            }
            else if (IsA(target, typeof(Matrix)))
            {
                return (Matrix)target;
            }
            else if (IsA(target, typeof(MatrixStack)))
            {
                var stack = target as MatrixStack;
                return stack.Matrix;
            }

            return GetFrame(loc, rot);
        }
        public static Vector3 GetOffset(Object vis)
        {
            if (IsA(vis, typeof(VisualLocation)))
            {
                var vl = vis as VisualLocation;
                var visual = vl.Visual;
                return Vector3.Multiply(vl.Point, -1.0f);
            }
            return vector(0, 0, 0);
        }
        public static Matrix GetFrame(Vector3 loc, Vector3 rot)
        {
            return
            Matrix.RotationYawPitchRoll(
                (float)rot.Y,
                (float)rot.X,
                (float)rot.Z)
            * Matrix.Translation(loc);
        }

        public static SpeedProfile GetSpeedProfile(Visual vis, Matrix frame, Object rate)
        {
            if (IsA(rate, typeof(SpeedProfile)))
            {
                return rate as SpeedProfile;
            }

            var time = System.Convert.ToDouble(rate);
            if (time <= 0.0)
            {
                return new SpeedProfile(0, 0, 0);
            }
            var cMatrix = vis.WorldMatrix;
            var tLoc = LocationOf(frame);
            var cLoc = LocationOf(cMatrix);
            var delta = tLoc - cLoc;
            var distance = delta.Length();
            if (distance <= 0.0)
            {
                return new SpeedProfile(0, 0, 0);
            }

            var speedGraph = new AccelerateCruiseDecelerateCalculator(
                distance,
                1.0,
                1.0,
                1.0
            );

            var cTime = speedGraph.TotalTime;
            speedGraph.ScaleTime(time / cTime);
            var v = speedGraph.CalculateSpeedAfterTime(speedGraph.TimeToStartCruise);
            var a = v / speedGraph.TimeToStartCruise;
            var d = v / (time - speedGraph.TimeToStartDeceleration);
            return new SpeedProfile(v, a, d);
        }

        #endregion

        #region Alignment Utilities

        public static void AlignFaceToFace(VisualLocation faceToMove, VisualLocation targetFace)
        {
            var p = targetFace.TransformToWorld(Vector3.Multiply(faceToMove.Point, -1));
            faceToMove.Visual.WorldLocation = p;
        }

        /// <summary>
        /// Transforms the local rotation (radians) to the world space, from the space of the given visual. 
        /// </summary>
        /// <param name="fromVisual"></param>
        /// <param name="rotation">The local rotation in radians</param>
        /// <returns></returns>
        public static Vector3 TransformToWorldRotation(Visual fromVisual, Vector3 rotation)
        {
            return Util.DecomposeAngles(Matrix.RotationYawPitchRoll(rotation.Y, rotation.X, rotation.Z) * fromVisual.ObjectToWorldMatrix());
        }

        /// <summary>
        /// Transforms the world rotation (radians) to the local space of the given visual.
        /// </summary>
        /// <param name="toVisual"></param>
        /// <param name="rotation">The world rotation in radians</param>
        /// <returns></returns>
        public static Vector3 TransformFromWorldRotation(Visual toVisual, Vector3 rotation)
        {
            var toMatrix = toVisual.Matrix;
            var worldMatrix = GetFrame(vector(0, 0, 0), rotation);
            return Util.DecomposeAngles(worldMatrix * toVisual.WorldToObjectMatrix());
        }

        /// <summary>
        /// Returns the the input angle as rounded to the nearest snap angle.
        /// </summary>
        /// <param name="inputAngle"></param>
        /// <param name="nearestAngle"></param>
        /// <returns></returns>
        public static double SnapAngle(double inputAngle, double snapAngle)
        {
            return Math.Round((inputAngle / snapAngle), 0) * snapAngle;
        }

        public static Vector3 Radians(Vector3 degrees)
        {
            return vector(
                    Util.Radians(degrees.X),
                    Util.Radians(degrees.Y),
                    Util.Radians(degrees.Z)
                );
        }

        public static Vector3 Degrees(Vector3 radians)
        {
            return vector(
                    Util.Degrees(radians.X),
                    Util.Degrees(radians.Y),
                    Util.Degrees(radians.Z)
                );
        }

        #endregion

        #region Visual Cloning

        /// <summary>
        /// Sets the number of visuals in a VisualList, by cloning or destroying visuals.
        /// Use when creating patterns of a given visual.
        /// </summary>
        /// <param name="visualList"></param>
        /// <param name="proto"></param>
        /// <param name="count"></param>
        public static void SetVisualListCount(VisualList visualList, Visual proto, int count)
        {
            visualList.RemoveNulls();
            if (count > 0 && visualList.Count < 1)
            {
                visualList.Remove(proto);
                visualList.Insert(0, proto);
            }
            while (visualList.Count < count)
            {
                var newVis = proto.Clone();
                newVis.Reparent(proto.Parent);
                visualList.Add(newVis);
            }
            while (visualList.Count > count)
            {
                var oldVis = visualList[visualList.Count - 1];
                visualList.Remove(oldVis);
                document.DestroyVisual(oldVis);
            }
        }

        /// <summary>
        /// Creates a 1D linear pattern, while populating the given visualList. Axis is normalized automatically.
        /// </summary>
        /// <param name="visualList"></param>
        /// <param name="proto">Visual to use for populating the visualList</param>
        /// <param name="axis">Vector3 normal of the pattern</param>
        /// <param name="spacing">Linear distance between the visuals in the pattern</param>
        /// <param name="count">Number of visuals to populate the list with</param>
        public static void SetLinearPattern(VisualList visualList, Visual proto, Vector3 axis, double spacing, int count)
        {
            SetVisualListCount(visualList, proto, count);

            axis = Vector3.Normalize(axis);
            var origin = proto.Location;
            var loc = new Vector3(origin);

            for (int x = 0; x < count; x++)
            {
                var v = visualList[x].Visual;
                v.Location = loc;
                loc = loc + Vector3.Multiply(axis, (float)spacing);
            }
        }
        /// <summary>
        /// Creates a 1D linear pattern, while populating the given visualList. Vector3 spacing is relative to the parent of proto.
        /// </summary>
        /// <param name="visualList"></param>
        /// <param name="proto">Visual to use for populating the visualList</param>
        /// <param name="axis">Vector3 normal of the pattern</param>
        /// <param name="spacing">Linear distance between the visuals in the pattern</param>
        /// <param name="count">Number of visuals to populate the list with</param>
        public static void SetLinearPattern(VisualList visualList, Visual proto, Vector3 spacing, int count)
        {
            SetVisualListCount(visualList, proto, count);

            var origin = proto.Location;
            var loc = new Vector3(origin);

            for (int x = 0; x < count; x++)
            {
                var v = visualList[x].Visual;
                v.Location = loc;
                loc = loc + spacing;
            }
        }

        /// <summary>
        /// Creates a 2D linear pattern, while populating the given visualList. Vector3 spacing is relative to the parent of proto.
        /// </summary>
        /// <param name="visualList"></param>
        /// <param name="proto"></param>
        /// <param name="spacing1"></param>
        /// <param name="spacing2"></param>
        /// <param name="count1"></param>
        /// <param name="count2"></param>
        public static void SetLinearPattern(VisualList visualList, Visual proto, Vector3 spacing1, Vector3 spacing2, int count1, int count2)
        {
            var count = count1 * count2;
            SetVisualListCount(visualList, proto, count);

            var origin = proto.Location;
            var loc = new Vector3(origin);
            var locX = vector(0, 0, 0);
            var locZ = vector(0, 0, 0);

            var i = 0;
            for (int x = 0; x < count1; x++)
            {
                for (int z = 0; z < count2; z++)
                {
                    var v = visualList[i].Visual;
                    v.Location = origin + locX + locZ;
                    locZ = locZ + spacing2;
                    i++;
                }
                locZ = vector(0, 0, 0);
                locX = locX + spacing1;
            }
        }

        /// <summary>
        /// Creates a 3D linear pattern, while populating the given visualList. Vector3 spacing is relative to the parent of proto.
        /// </summary>
        /// <param name="visualList"></param>
        /// <param name="proto"></param>
        /// <param name="spacing1"></param>
        /// <param name="spacing2"></param>
        /// <param name="spacing3"></param>
        /// <param name="count1"></param>
        /// <param name="count2"></param>
        /// <param name="count3"></param>
        public static void SetLinearPattern(VisualList visualList, Visual proto, Vector3 spacing1, Vector3 spacing2, Vector3 spacing3, int count1, int count2, int count3)
        {
            var count = count1 * count2 * count3;
            SetVisualListCount(visualList, proto, count);

            var origin = proto.Location;
            var locX = vector(0, 0, 0);
            var locZ = vector(0, 0, 0);
            var locY = vector(0, 0, 0);

            var i = 0;
            for (int x = 0; x < count1; x++)
            {
                for (int z = 0; z < count2; z++)
                {
                    for (int y = 0; y < count3; y++)
                    {
                        var v = visualList[i].Visual;
                        v.Location = origin + locX + locZ + locY;
                        locY = locY + spacing3;
                        i++;
                    }
                    locY = vector(0, 0, 0);
                    locZ = locZ + spacing2;
                }
                locZ = vector(0, 0, 0);
                locX = locX + spacing1;
            }
        }


        /// <summary>
        /// Creates a 1D linear pattern, while populating the given visualList. Distributes spacing over the distance between start and end locations. Locations are relative to the parent of proto.
        /// </summary>
        /// <param name="visualList"></param>
        /// <param name="proto"></param>
        /// <param name="start"></param>
        /// <param name="end"></param>
        /// <param name="count"></param>
        public static void SetLinearPattern(VisualList visualList, Visual proto, Vector3 start, Vector3 end, int count)
        {
            SetVisualListCount(visualList, proto, count);
            var delta = end - start;
            var spacing = count < 2 ? 0.0 : delta.Length() / (count - 1);

            var axis = Vector3.Normalize(delta);
            var origin = count < 2 ? start + Vector3.Multiply(end - start, (float)0.5) : start;
            var loc = new Vector3(origin);

            for (int x = 0; x < count; x++)
            {
                var v = visualList[x].Visual;
                v.Location = loc;
                loc = loc + Vector3.Multiply(axis, (float)spacing);
            }
        }

        #endregion

        #region Graphics

        /// <summary>
        /// Draws a PolyLine of the BoundingBox of the given visual
        /// </summary>
        /// <param name="visual"></param>
        /// <param name="name"></param>
        /// <param name="color"></param>
        /// <returns>DrawingBlockVisual</returns>
        public static DrawingBlockVisual DrawBounds(Visual visual, String name, Color color)
        {
            //create boundary
            var x = visual.FrontFace.Point.X;
            var y = visual.TopFace.Point.Y;
            var z = visual.LeftFace.Point.Z;

            var pointList = new List<Vector3>() {
				// left top
				vector( -x, y, z ),
                vector( x, y, z ),

				// back top
				vector( -x, y, -z ),
                vector( -x, y, z ),

				// right top
				vector( -x, y, -z ),
                vector( x, y, -z ),

				// front top
				vector( x, y, -z ),
                vector( x, y, z ),

				// left botton
				vector( -x, -y, z ),
                vector( x, -y, z ),

				// back botton
				vector( -x, -y, -z ),
                vector( -x, -y, z ),

				// right botton
				vector( -x, -y, -z ),
                vector( x, -y, -z ),

				// front botton
				vector( x, -y, -z ),
                vector( x, -y, z ),

				// xz
				vector( -x, -y, -z ),
                vector( -x, y, -z ),

				// Xz
				vector( x, -y, -z ),
                vector( x, y, -z ),

				// xZ
				vector( -x, -y, z ),
                vector( -x, y, z ),

				// XZ
				vector( x, -y, z ),
                vector( x, y, z )
            };

            var points = pointList.ToArray();
            return DrawPolyLine(visual, name, points, color);
        }

        /// <summary>
        /// Draws a PolyLine X from the four corners of the given face
        /// </summary>
        /// <param name="visual"></param>
        /// <param name="name"></param>
        /// <param name="face"></param>
        /// <param name="color"></param>
        /// <returns>DrawingBlockVisual</returns>
        public static DrawingBlockVisual DrawXOnFace(Visual visual, String name, VisualLocation face, Color color)
        {

            var size = vector(visual.FrontFace.Point.X, visual.TopFace.Point.Y, visual.LeftFace.Point.Z);
            var sizeN = Vector3.Multiply(size, -1);
            var normal = face.Normal;
            var pos = face.Point;
            var inverted = vector(-Math.Abs(normal.X), -Math.Abs(normal.Y), -Math.Abs(normal.Z)) + vector(1, 1, 1);
            var crossed = new Vector3(inverted);
            if (crossed.X > 0)
            {
                crossed.X = -crossed.X;
            }
            else if (crossed.Y > 0)
            {
                crossed.Y = -crossed.Y;
            }

            var flatA = Vector3UnitMultiply(inverted, size);
            var flatAN = Vector3.Multiply(flatA, -1);

            var flatB = Vector3UnitMultiply(crossed, size);
            var flatBN = Vector3.Multiply(flatB, -1);

            var p1 = flatA + pos;
            var p2 = flatAN + pos;
            var p3 = flatB + pos;
            var p4 = flatBN + pos;

            var pointList = new List<Vector3>()
            {
                p1,
                p2,
                p3,
                p4
            };

            var points = pointList.ToArray();
            return DrawPolyLine(visual, name, points, color);
        }

        /// <summary>
        /// Draws a PolyLine X at the center of the given visual, to the bounds of the visual, facing the direction of the given normal
        /// </summary>
        /// <param name="visual"></param>
        /// <param name="name"></param>
        /// <param name="normal"></param>
        /// <param name="color"></param>
        /// <returns>DrawingBlockVisual</returns>
        public static DrawingBlockVisual DrawXInCenter(Visual visual, String name, Vector3 normal, Color color)
        {
            var size = vector(visual.FrontFace.Point.X, visual.TopFace.Point.Y, visual.LeftFace.Point.Z);
            var sizeN = Vector3.Multiply(size, -1);
            var pos = vector(0, 0, 0);
            var inverted = vector(-Math.Abs(normal.X), -Math.Abs(normal.Y), -Math.Abs(normal.Z)) + vector(1, 1, 1);
            var crossed = new Vector3(inverted);
            if (crossed.X > 0)
            {
                crossed.X = -crossed.X;
            }
            else if (crossed.Y > 0)
            {
                crossed.Y = -crossed.Y;
            }

            var flatA = Vector3UnitMultiply(inverted, size);
            var flatAN = Vector3.Multiply(flatA, -1);

            var flatB = Vector3UnitMultiply(crossed, size);
            var flatBN = Vector3.Multiply(flatB, -1);

            var p1 = flatA + pos;
            var p2 = flatAN + pos;
            var p3 = flatB + pos;
            var p4 = flatBN + pos;

            var pointList = new List<Vector3>()
            {
                p1,
                p2,
                p3,
                p4
            };

            var points = pointList.ToArray();
            return DrawPolyLine(visual, name, points, color);
        }

        /// <summary>
        /// Draws a PolyLine X at the center of the given visual, of the given size, facing the direction of the given normal
        /// </summary>
        /// <param name="visual"></param>
        /// <param name="name"></param>
        /// <param name="size"></param>
        /// <param name="normal"></param>
        /// <param name="color"></param>
        /// <returns></returns>
        public static DrawingBlockVisual DrawXInCenter(Visual visual, String name, Vector3 size, Vector3 normal, Color color)
        {
            var sizeN = Vector3.Multiply(size, -1);
            var pos = vector(0, 0, 0);
            var inverted = vector(-Math.Abs(normal.X), -Math.Abs(normal.Y), -Math.Abs(normal.Z)) + vector(1, 1, 1);
            var crossed = new Vector3(inverted);
            if (crossed.X > 0)
            {
                crossed.X = -crossed.X;
            }
            else if (crossed.Y > 0)
            {
                crossed.Y = -crossed.Y;
            }

            var flatA = Vector3UnitMultiply(inverted, size);
            var flatAN = Vector3.Multiply(flatA, -1);

            var flatB = Vector3UnitMultiply(crossed, size);
            var flatBN = Vector3.Multiply(flatB, -1);

            var p1 = flatA + pos;
            var p2 = flatAN + pos;
            var p3 = flatB + pos;
            var p4 = flatBN + pos;

            var pointList = new List<Vector3>()
            {
                p1,
                p2,
                p3,
                p4
            };

            var points = pointList.ToArray();
            return DrawPolyLine(visual, name, points, color);
        }

        /// <summary>
        /// Draws a PolyLine, connecting the given points
        /// </summary>
        /// <param name="visual"></param>
        /// <param name="name"></param>
        /// <param name="points"></param>
        /// <param name="color"></param>
        /// <returns>DrawingBlockVisual</returns>
        public static DrawingBlockVisual DrawPolyLine(Visual visual, String name, Vector3[] points, Color color)
        {
            var polyLine = visual.FindImmediateChild(name);
            if (polyLine != null) { document.DestroyVisual(polyLine); }
            var line = Demo3D.Visuals.DrawingBlockVisual.CreatePolyLine(
                document,
                points,
                color
            );

            line.SelectParentWhenPicked = true;
            line.Name = name;
            line.Reparent(visual);
            line.Matrix = Matrix.Identity;
            return line;
        }

        #endregion

        #region String
        public static List<String> FindTagsInString(String str, char s, char e)
        {
            var list = new List<String>();
            String pattern = @"\" + s + "([^\\" + e + "\\" + s + "]+)\\" + e;
            foreach (Match m in Regex.Matches(str, pattern))
            {
                list.Add(m.Groups[1].Value);
            }
            return list;
        }
        public static String FindTagInString(String str, String s, String e)
        {
            var tagStart = str.IndexOf(s);
            var tagEnd = str.LastIndexOf(e);

            if (tagStart >= 0 && tagEnd > tagStart)
            {
                return str.Substring(tagStart + s.Length, tagEnd - (tagStart + s.Length));
            }

            return "";

        }
        public static String RemoveTagsFromString(String xpr, List<String> tags)
        {
            var newXpr = xpr;
            foreach (var tag in tags)
            {
                var rTag = "<" + tag + ">";
                newXpr = newXpr.Replace(rTag, tag);
            }
            return newXpr;
        }
        #endregion

        #region Distribution
        public static Distribution CreateDistribution(String name)
        {
            return new Distribution(name);
        }

        public class Distribution
        {
            public String Name { get; }
            int seed;
            Random Gen;
            double Maximum;
            List<KeyValuePair<Object, double>> ValuePairs;

            public Distribution(String name)
            {
                Name = name;
                seed = GetSeed(name);
                Gen = new System.Random(seed);
                ValuePairs = new List<KeyValuePair<object, double>>();
            }

            public void AddChoice(Object item, double probability)
            {
                var newPair = new KeyValuePair<Object, Double>(item, probability);
                ValuePairs.Add(newPair);
                Maximum = Maximum + probability;
            }

            public void RemoveChoice(Object item)
            {
                var pair = ValuePairs.Find((v) => v.Key == item);
                var probability = pair.Value;
                ValuePairs.Remove(pair);
                Maximum = Maximum - probability;
            }

            public void ClearChoices()
            {
                ValuePairs.Clear();
                Maximum = 0.0;
            }

            public Object Next()
            {
                var rand = Gen.NextDouble() * Maximum;
                var bottom = 0.0;
                var top = 0.0;
                foreach (var vp in ValuePairs)
                {
                    var v = vp.Value;
                    top = bottom + v;
                    if (rand >= bottom && rand <= top)
                    {
                        return vp.Key;
                    }
                    bottom = top;
                }
                return null;
            }

            private int GetSeed(String key)
            {
                var chars = key.ToCharArray();
                int v = 0;
                for (int i = chars.Length - 1; i >= 0; i--)
                {
                    v <<= 8;
                    v += System.Convert.ToInt32(chars[i]);
                }
                return v;
            }
        }

        [QuickLogic("New Distribution {name}")]
        [Description("Gets a new Distribution Object")]
        public static Distribution Q_CreateDistribution(Visual sender, String name)
        {
            return CreateDistribution(name);
        }
        [QuickLogic("Add Choice {item} of {probability} to {distribution}")]
        [Description("Adds a choice Object with Distribution to the given Distribution object")]
        public static void Q_AddChoice(Visual sender, Object distribution, Object item, double probability)
        {
            var dist = distribution as Distribution;
            dist.AddChoice(item, probability);
        }
        [QuickLogic("Remove Choice {item} from {distribution}")]
        [Description("Removes the given choice, from the given Distribution")]
        public static void Q_RemoveChoice(Visual sender, Object distribution, Object item)
        {
            var dist = distribution as Distribution;
            dist.RemoveChoice(item);
        }
        [QuickLogic("Clear Choices from {distribution}")]
        [Description("Clears all chaoices from the given Distribution")]
        public static void Q_ClearChoices(Visual sender, Object distribution)
        {
            var dist = distribution as Distribution;
            dist.ClearChoices();
        }
        [QuickLogic("Next from {distribution}")]
        [Description("Gets the next value from the given Distribution")]
        public static Object Q_Next(Visual sender, Object distribution)
        {
            var dist = distribution as Distribution;
            return dist.Next();
        }

        #endregion

        #region Snap to Conveyor
        public enum ConveyorSide
        {
            Auto = 0,
            Left = 1,
            Right = 2,
            Inner = 3,
            Outer = 4
        }

        /// <summary>
        /// Snap the given BoxVisual to the side of the given ConveyorVisual. Requires AttahcToConveyor = true.
        /// </summary>
        /// <param name="boxVisual"></param>
        /// <param name="conveyor"></param>
        /// <param name="side"></param>
        /// <param name="position"></param>
        public static void SnapToConveyorSide(BoxVisual boxVisual, ConveyorVisual conveyor, ConveyorSide side, double position)
        {
            SnapToConveyorSide(boxVisual, conveyor, side, position, vector(0, 0, 0));
        }
        public static void SnapToConveyorSide(BoxVisual boxVisual, ConveyorVisual conveyor, ConveyorSide side, double position, Vector3 offset)
        {
            var depth = boxVisual.Depth;
            var width = conveyor.Width;
            double sign = 1.0;
            var isPositive = true;
            var tPos = position;
            var curve = conveyor as CurveConveyor;
            if (curve != null)
            {
                isPositive = curve.Angle > 0;
            }

            switch (side)
            {
                case ConveyorSide.Auto:
                    sign = IsOnLeftSide(boxVisual, conveyor) ? 1.0 : -1.0;
                    break;
                case ConveyorSide.Left:
                    sign = 1.0;
                    break;
                case ConveyorSide.Right:
                    sign = -1.0;
                    break;
                case ConveyorSide.Inner:
                    sign = isPositive ? -1.0 : 1.0;
                    break;
                case ConveyorSide.Outer:
                    sign = isPositive ? 1.0 : -1.0;
                    break;
            }

            if (curve != null)
            {
                if (isPositive == sign > 0)
                {
                    tPos = TransformArcLength(position, curve.Radius, curve.OuterRadius + (depth / 2) + offset.Z);
                }
                else
                {
                    tPos = TransformArcLength(position, curve.Radius, curve.InnerRadius - (depth / 2) - offset.Z);
                }
            }
            if (sign < 0)
            {
                offset.Z = -offset.Z;
            }
            boxVisual.Tracking.Offset.Vector3 = offset + vector(0, 0, (sign * ((width + depth) / 2)));
            boxVisual.AttachPosition.Expression = "(" + tPos + ")";
            boxVisual.AttachToVisual(conveyor, AttachDirection.Forwards);
        }

        public static bool IsOnLeftSide(Visual visual, ConveyorVisual conveyor)
        {
            var local = conveyor.TransformFromWorld(visual.WorldLocation);
            if (conveyor is CurveConveyor)
            {
                var r = (conveyor as CurveConveyor).Radius;
                var outside = local.Length() > r;
                var isPositive = (conveyor as CurveConveyor).Angle > 0;

                if (isPositive)
                {
                    return outside;
                }
                else
                {
                    return !outside;
                }
            }
            else
            {
                return local.Z > 0;
            }
        }

        #endregion

        /// <summary>
        /// Creates a BoxVisual of the given size (cubed) and color, that will delete its self on the next OnReset event. Positions the box according to visualTarget and Vector3 point.
        /// If visualTarget is null, point is in World space, if not null, point is relative to visualTarget.
        /// </summary>
        /// <param name="visualTarget"></param>
        /// <param name="point"></param>
        /// <param name="size"></param>
        /// <param name="color"></param>
        /// <returns></returns>
        public static BoxVisual RenderTempPoint(Visual visualTarget, Vector3 point, double size, Color color)
        {
            var p = document.CreateVisual<BoxVisual>();
            var tName = visualTarget == null ? "World" : visualTarget.Name;
            p.Type = "RenderTempPoint";
            p.Name = "RTP[" + tName + "," + point.ToString() + "]";
            p.Width = size;
            p.Depth = size;
            p.Height = size;
            p.Material.Color = color;
            p.ShowControlPoints = false;
            p.WorldLocation = visualTarget == null ? point : visualTarget.TransformToWorld(point);
            p.Script = document.Resources.Scripts.Find("ComponentUtils");
            p.SetNativeObject(new RenderTempPointNO(p));
            return p;
        }

        /// <summary>
        /// Class that deletes its visual on OnReset event.
        /// </summary>
        private class RenderTempPointNO : NativeObject
        {
            public RenderTempPointNO(Visual sender)
            {

            }
            [Auto]
            void OnReset(Visual sender)
            {
                document.DestroyVisual(sender);
            }
        }

        #region QuickLogic Widgets
        [QuickLogic("Delivery Connector {currentStation} to {targetStation}")]
        public static String Q_DeliveryConnector(Visual sender, Visual currentStation, Visual targetStation)
        {
            var routing = new ConnectedRoutingDijkstra(currentStation, targetStation);
            var route = routing.Route;
            if (route == null) { return ""; }
            var pair = routing.FirstTransfer;
            return pair.From.Name;
        }

        [QuickLogic("Routing Target for {load}")]
        public static Visual Q_RoutingTarget(Visual sender, Visual load)
        {
            var routingTargets = load.GetCustomPropertyValue<VisualList>("RoutingTargets");
            if (routingTargets == null || routingTargets.Count < 1) { return null; }
            return routingTargets[0].Visual;
        }

        [QuickLogic("Highlight {visual} in {color}")]
        public static void Q_Highlight(Visual sender, Visual visual, Color color)
        {
            //HighlightVisuals(visual, color);
            app.BuilderTool.PreviewVisual(visual, color);
        }
        [QuickLogic("Clear Highlight {visual}")]
        public static void Q_ClearHighlight(Visual sender, Visual visual)
        {
            app.BuilderTool.Preview(null);
            app.Redraw();
        }



        #endregion

        #region VersionControl
        public static Version GetNewVersion()
        {
            var startDate = new DateTime(2015, 1, 1).ToUniversalTime();
            var now = DateTime.Now.ToUniversalTime();
            var span = now - startDate;
            return new Version(1, 0, span.Days, now.Hour * 100 + now.Minute);
        }
        public static String DateFromVersion(String version)
        {
            var startDate = new DateTime(2015, 1, 1).ToUniversalTime();
            var parts = version.Split('.');
            if (parts.Length < 4)
            {
                return "error";
            }
            var day = Convert.ToInt32(parts[2]);
            var time = Convert.ToInt32(parts[3]);
            var hours = (int)(time / 100);
            var minutes = time - (hours * 100);
            var date = startDate.AddDays(day);
            var yyyy = date.Year.ToString();
            var mm = date.Month.ToString();
            var dd = date.Day.ToString();

            return yyyy + "." + mm + "." + dd + " @ " + hours + ":" + minutes;
        }
        #endregion

    }
}
