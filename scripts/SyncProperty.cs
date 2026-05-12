using System;
using System.Collections;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using Demo3D.Components;
using Demo3D.Native;
using Demo3D.Utilities;
using Demo3D.Visuals;


[assembly: AssemblyVersion("1.0.2414.416")]
/*
 * プロパティを連携させるビジュアル
 */

[Auto]
public class SyncProperty : NativeObject
{

    BoxVisual boxVisual;

    [Auto, Category("About"), Description("Script Version"), ReadOnly(true)]
    SimplePropertyValue<String> Version;
    [Auto, Category("About"), Description("Script Version Date UTC"), ReadOnly(true)]
    SimplePropertyValue<String> VersionDate;

    //設定の保存用Table
    [Auto, Category("Config"), Description("Sync Setting"), ReadOnly(true)]
    CustomPropertyValue<Demo3D.Common.TableReference> DataLinkInfo;

    //----------------------------------------------------------------------------------------------------
    public SyncProperty(Visual sender) : base(sender)
    {
        Version.Value = Assembly.GetExecutingAssembly().GetName().Version.ToString();
        VersionDate.Value = ComponentUtils.DateFromVersion(Version.Value);
        print(ComponentUtils.GetNewVersion());
        boxVisual = sender as BoxVisual;
        Configure();
    }
    //----------------------------------------------------------------------------------------------------
    void Configure()
    {
        MakeCustomProperties();
    }
    //----------------------------------------------------------------------------------------------------
    [Auto]
    void OnReset(Visual sender)
    {
        MakeCustomProperties();
    }
    //----------------------------------------------------------------------------------------------------
    [Auto]
    void OnInitialize(Visual sender)
    {

    }
    [Auto] void OnCustomPropertyUpdated(Visual sender, String name)
    {
        SetUpdateProperty(name);
    }
    //プロパティの作成
    #region Property definition
    //----------------------------------------------------------------------------------------------------
    void MakeCustomProperties()
    {
        //プロパティ設定情報(From To Type)
        var tbl = (System.Data.DataTable)DataLinkInfo.Value;
        //プロパティ作成
        foreach (System.Data.DataRow row in tbl.Rows)
        {
            MakeCustomProperty(row);
        }
        //不要なプロパティが設定されていないか確認
        PropertyCheck("From");
        PropertyCheck("To");

    }
    //----------------------------------------------------------------------------------------------------
    /// <summary>
    /// カスタムプロパティの作成
    /// </summary>
    void MakeCustomProperty(System.Data.DataRow row)
    {
        //プロパティ名
        var propName1 = (String)row["From"];
        var propName2 = (String)row["To"];
        //プロパティタイプ
        var propType = (String)row["Type"];
        MakeProperty(propName1, propType, "From");
        MakeProperty(propName2, propType, "To");
    }
    void MakeProperty(String propName, String propType, String propCategory)
    {
        //プロパティ作成（カテゴリ：From To）
        if (!boxVisual.HasCustomProperty(propName))
        {
            CustomProperty cp = null;
            switch (propType)
            {
                //Boolean
                case "Boolean":
                    cp = boxVisual.AddCustomProperty(propName, typeof(Boolean), true, "");
                    break;
                case "String":
                    cp = boxVisual.AddCustomProperty(propName, typeof(String), "", "");
                    break;
                case "Int":
                    cp = boxVisual.AddCustomProperty(propName, typeof(Int32), 0, "");
                    break;
                case "Float":
                    cp = boxVisual.AddCustomProperty(propName, typeof(float), 0.0, "");
                    break;
                default:
                    print("Other");
                    //タイプが存在しない場合
                    break;
            }
            if(cp != null) 
            {
                cp.Category = propCategory;
                if(propCategory == "To")
                {
                    cp.ReadOnly = true;
                }
                else
                {
                    cp.ReadOnly = false;
                }
            }
        }
        else
        {
            //カテゴリとタイプチェック
            //タイプが違う場合は再作成
            var cp = boxVisual.FindCustomProperty(propName);
            System.Type checkType = null;
            switch (propType)
            {
                //Boolean
                case "Boolean":
                    checkType = typeof(Boolean);
                    break;
                case "String":
                    checkType = typeof(String);
                    break;
                case "Int":
                    checkType = typeof(Int32);
                    break;
                case "Float":
                    checkType = typeof(float);
                    break;
                default:
                    break;
            }
            if (cp.Type != checkType)
            {
                //削除して再作成
                boxVisual.RemoveCustomProperty(propName);
                MakeProperty(propName, propType, propCategory);
            }
            else
            {
                cp.Category = propCategory;
                if (propCategory == "To")
                {
                    cp.ReadOnly = true;
                }
                else
                {
                    cp.ReadOnly = false;
                }

            }
        }
    }
    //不必要なプロパティを削除する
    void PropertyCheck(String propCategory)
    {
        //プロパティ設定情報(From To Type)
        var tbl = (System.Data.DataTable)DataLinkInfo.Value;
        var setPropList = new System.Collections.ArrayList();
        //プロパティリスト
        foreach (Demo3D.Utilities.CustomProperty cp in boxVisual.CustomProperties)
        {
            //カテゴリチェック（FromまたはToのカテゴリにあるプロパティが対象）
            if (cp.Category == propCategory)
            {
                var expression = propCategory + " = '" + cp.Name + "'";
                if (tbl.Select(expression, "").Length == 0)
                {
                    //削除対象のプロパティ名
                    setPropList.Add(cp.Name);
                }
            }
        }
        //プロパティ削除
        for (int i = 0; i < setPropList.Count; i++)
        {
            boxVisual.RemoveCustomProperty(setPropList[i].ToString());
        }
    }
    //プロパティの更新
    void SetUpdateProperty(String propName)
    {
        var cp = boxVisual.FindCustomProperty(propName);
        if (cp.Category != "From")
        {
            return;
        }
        //対応するプロパティの取得（複数有）
        //プロパティ設定情報(From To Type)
        var tbl = (System.Data.DataTable)DataLinkInfo.Value;
        var expression = "From" + " = '" + cp.Name + "'";
        var rows = tbl.Select(expression, "");
        for (int i = 0; i < rows.Length; i++)
        {
            var row = rows[i];
            var cpTo = boxVisual.FindCustomProperty(row["To"].ToString());
            if (cpTo.Category == "To")
            {
                if(cp.Type == cpTo.Type)
                {
                    cpTo.Value = cp.Value;
                }
            }
        }
    }
    #endregion
}