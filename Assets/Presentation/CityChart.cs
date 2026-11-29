using System;
using UnityEngine;

namespace PawnStories
{
    internal static class CityChart
    {
        internal static void Line(Vector2 a, Vector2 b, Color color, float thickness = 2)
        {
            Vector2 delta = b-a;
            if (delta.sqrMagnitude < .0001f) return;
            var matrix = GUI.matrix;
            GUIUtility.RotateAroundPivot(Mathf.Atan2(delta.y, delta.x)*Mathf.Rad2Deg,a);
            MetricBar.Paint(new Rect(a.x,a.y-thickness/2,delta.magnitude,thickness),color);
            GUI.matrix = matrix;
        }

        public static void Draw(float[] model,float[] values,string left,string right,string unit,Func<int,string> hover, bool percent)
        {
            Rect r = GUILayoutUtility.GetRect(1,154,GUILayout.ExpandWidth(true));
            if (Event.current.type == EventType.Layout) return;
            var plot = new Rect(r.x+55,r.y+6,Mathf.Max(1,r.width-70),112);
            MetricBar.Paint(plot,new Color(.085f,.13f,.17f));
            float max = .001f;
            foreach(float v in model) max = Mathf.Max(max,v);
            if(values != null) foreach(float v in values) max = Mathf.Max(max,v);
            for(int k=0;k<=2;k++)
            {
                float t=k*.5f, y=plot.yMax-t*plot.height;
                GUI.Label(new Rect(r.x,y-10,54,20),percent ? (max*t).ToString("P0") : (max*t).ToString("0.#"));
                MetricBar.Paint(new Rect(plot.x,y,plot.width,1),new Color(.22f,.28f,.32f));
            }
            Vector2 Point(int i,float v) => new Vector2(plot.x+(i+.5f)*plot.width/model.Length,plot.yMax-v/max*plot.height);
            for(int i=0;i<model.Length;i++)
            {
                if(values != null)
                {
                    var p=Point(i,values[i]);
                    float bin=plot.width/model.Length;
                    MetricBar.Paint(new Rect(p.x-bin*.38f,p.y,bin*.76f,plot.yMax-p.y),MetricBar.Blue);
                }
                if(i>0) Line(Point(i-1,model[i-1]),Point(i,model[i]),MetricBar.Gold);
                else MetricBar.Paint(new Rect(Point(i,model[i]).x,Point(i,model[i]).y,3,3),MetricBar.Gold);
            }
            GUI.Label(new Rect(plot.x,plot.yMax+3,100,22),left);
            GUI.Label(new Rect(plot.center.x-44,plot.yMax+3,140,22),unit);
            GUI.Label(new Rect(plot.xMax-45,plot.yMax+3,70,22),right);
            if(plot.Contains(Event.current.mousePosition))
            {
                int index=Mathf.Clamp((int)((Event.current.mousePosition.x-plot.x)/plot.width*model.Length),0,model.Length-1);
                GUI.Label(plot,new GUIContent("",hover(index)),GUIStyle.none);
            }
        }
    }
}
