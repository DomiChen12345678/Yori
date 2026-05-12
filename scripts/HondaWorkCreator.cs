using System;
using System.Collections;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using Demo3D.Native;
using Demo3D.Utilities;
using Demo3D.Visuals;

[Auto] public class HondaWorkCreator : NativeObject {
    //ワークを発生させるときのユーティリティとして作成するカタログ
    //ホンダのワークが曲面が多く、処理の負荷が高い
    //回避をどうするか？

    //物理形状（Mesh、Convexの選択）
    //組立時（ホワイトボディも検討に含む）


    //機能
    /*
     * １．ワークの発生
     * ２．発生時に移動（発生位置から指定位置へ：ロケーション設定）
     * 上記で終了
     */

    #region Property Setting
    //対象のVisual
    [Category("Control"), Description("対象のVisual"), DefaultValue(null)]
    [Auto] SimplePropertyValue<VisualReference> TargetServerLoadSource;
    //移動先（指定ビジュアル）
    [Category("Control"), Description("移動先のVisual"), DefaultValue(null)]
    [Auto] SimplePropertyValue<VisualReference> MoveToWork;
    //ServerLoadsSourceCreate（Trueがセットされた場合ServerLoadSourceのフラグ立てる）
    [Category("Control"), Description("サーバーロードソースのCreateLoadのインターフェース"), DefaultValue(false)]
    [Auto] SimplePropertyValue<Boolean> CreateLoad;
    //ServerLoadsSourceCreate（Trueがセットされた場合の待ち時間）
    [Category("Control"), Description("Trueセット時の待ち時間"), DefaultValue(0.2)]
    [Auto] SimplePropertyValue<TimeProperty> WaitTime;
    #endregion
    public HondaWorkCreator(Visual sender) : base(sender) {}
    
    [Auto] void OnReset(Visual sender) {
        SetListener();
    }
    [Auto]
    void OnInitialize(Visual sender)
    {
        SetListener();
    }
    //ServerLoadSourceのCreateLoadPropertyがTrueでも一度falseをセットしてTrueをセットする
    [Auto]
    IEnumerable OnCreateLoadUpdated(Visual sender,Boolean value,Boolean oldValue)
    {
        if (TargetServerLoadSource.Value == null)
        {
            yield break;
        }
        var vis = TargetServerLoadSource.Value.Visual;
        foreach (var aspect in vis.AllAspects)
        {
            var aspectname = aspect.GetType().ToString();
            if (aspectname.IndexOf("Demo3D.Components.ServerLoadSource") > -1)
            {
                var objtype = aspect.GetType();
                var property = objtype.GetProperty("CreateLoad");
                if (value)
                {
                    //実行時以外は待たない
                    if (app.Running)
                    {
                        yield return Wait.ForSeconds(WaitTime.Value);
                    }
                    if ((Boolean)property.GetValue(aspect))
                    {
                        property.SetValue(aspect, false);
                    }
                    property.SetValue(aspect, true);
                }
                yield break;
            }
        }
    }
    #region Function definition 
    private void CheckTargetServerLoadSouce(Demo3D.Visuals.Visual visual)
    {
        if (TargetServerLoadSource != null)
        {
            var targetVis = TargetServerLoadSource.Value.Visual;
            //厳密に判断するとすり抜ける可能性があるため以下で丸めて比較
            var targetVector = new Vector3Property(0, 0, 0);
            var checkVector = new Vector3Property(0, 0, 0);
            targetVector.X = (float)Math.Round(targetVis.WorldLocationX, 3, MidpointRounding.AwayFromZero);
            targetVector.Y = (float)Math.Round(targetVis.WorldLocationY, 3, MidpointRounding.AwayFromZero);
            targetVector.Z = (float)Math.Round(targetVis.WorldLocationZ, 3, MidpointRounding.AwayFromZero);
            checkVector.X = (float)Math.Round(visual.WorldLocationX, 3, MidpointRounding.AwayFromZero);
            checkVector.Y = (float)Math.Round(visual.WorldLocationY, 3, MidpointRounding.AwayFromZero);
            checkVector.Z = (float)Math.Round(visual.WorldLocationZ, 3, MidpointRounding.AwayFromZero);
            //同じロケーションならServerLoadSouceから生成された物とみなす
            if (targetVector.Equals(checkVector))
            {
                //----------------------------------------------------------------------
                //Physics関係のOff（MeshまたはConvexの検索）
                var pgas = visual.FindAspect<PhysicsGeometryAspect>();
                print(visual.FindVisualAndAncestorsAspect<Demo3D.Visuals.LoadAspect>());
                if (pgas == null)
                {
                    return;
                }
                pgas.IsEnabled = false;
                //----------------------------------------------------------------------
                //Kinematic True
                var rgas = visual.FindAspect<RigidBodyAspect>();
                print(visual.HasAspect<RigidBodyAspect>());
                if (rgas != null)
                {
                    rgas.Kinematic = true; ;
                }
                //----------------------------------------------------------------------
                //Physics On
                pgas.IsEnabled = true;
                //指定場所へ移動
                if (MoveToWork.Value.Visual != null)
                {
                    visual.WorldLocation = MoveToWork.Value.Visual.WorldLocation;
                    visual.WorldRotationRadians = MoveToWork.Value.Visual.WorldRotationRadians;
                }
                //※基本的にはKinematicはTrueのままで今回は実行する
            }
        }
    }
    private void SetListener()
    {
        app.Document.Scene.OnVisualAdded.NativeListeners -= _OnVisualAdded;
        app.Document.Scene.OnVisualAdded.NativeListeners += _OnVisualAdded;
        app.Document.Scene.OnVisualRemoved.NativeListeners -= _OnVisualRemoved;
        app.Document.Scene.OnVisualRemoved.NativeListeners += _OnVisualRemoved;
    }
    private void RemoveListener()
    {
        document.Scene.OnVisualAdded.NativeListeners -= _OnVisualAdded;
        document.Scene.OnVisualRemoved.NativeListeners -= _OnVisualRemoved;
    }
    #endregion
    #region EventListeners definition 
    void _OnVisualAdded(Demo3D.Visuals.Visual visual)
    {
        //ChackTargetServerLoadSouce
        CheckTargetServerLoadSouce(visual);
    }
    void _OnVisualRemoved(Demo3D.Visuals.Visual visual)
    {
        if (this.Visual.Equals(visual))
        {
            RemoveListener();
        }
    }
    #endregion
}