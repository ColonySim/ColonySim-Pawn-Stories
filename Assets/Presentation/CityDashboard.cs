using System;
using System.Collections.Generic;
using UnityEngine;

namespace PawnStories
{
    internal sealed class CityDashboard
    {
        readonly CitySimulation city;
        readonly MetricBar tooltip = new();
        readonly GUIStyle title, heading, small, number;
        readonly string[] axes, skills;
        readonly string[][] groups;
        static readonly string[] Tabs = { "Город", "Группы", "Жители", "Знания" };
        static readonly string[] Times = { "Ⅱ", "1×", "4×", "16×" };
        static readonly int[] Rates = { 0,1,4,16 };
        readonly List<CityResident> members = new();
        readonly float[] theory = new float[20], observed = new float[20];
        int tab, speed=1, axis=0, group, otherAxis, otherGroup, skill, selected, rosterPage, observations, lastTurn=-1, quantity=1, scope, series, initial;
        bool dirty=true;
        double credit;
        string feedback;
        Vector2 scroll;

        public CityDashboard(CitySimulation city)
        {
            this.city=city;
            axes=new string[city.Design.axes.Length+1]; axes[0]="Весь город";
            groups=new string[axes.Length][];
            for(int i=1;i<axes.Length;i++)
            {
                axes[i]=city.Design.axes[i-1].name;
                groups[i]=Array.ConvertAll(city.Design.axes[i-1].groups,g=>g.name);
            }
            skills=Array.ConvertAll(city.Design.skills,k=>k.name);
            title=new GUIStyle(GUI.skin.label){fontSize=23,fontStyle=FontStyle.Bold};
            heading=new GUIStyle(GUI.skin.label){fontSize=17,fontStyle=FontStyle.Bold};
            small=new GUIStyle(GUI.skin.label){fontSize=14,wordWrap=true};
            number=new GUIStyle(small){richText=true};
        }

        public void Update(float elapsed)
        {
            credit=Math.Min(32,credit+elapsed*Rates[speed]);
            while(credit>=1){city.Step(); credit--;}
        }

        public void Draw()
        {
            float scale=Mathf.Min(1,Screen.width/620f);
            var matrix=GUI.matrix;
            GUI.matrix=Matrix4x4.Scale(new Vector3(scale,scale,1));
            float w=Screen.width/scale,h=Screen.height/scale, margin=Mathf.Max(12,(w-1000)/2);
            MetricBar.Paint(new Rect(0,0,w,h),new Color(.06f,.09f,.12f));
            GUILayout.BeginArea(new Rect(margin,8,w-2*margin,h-16));
            GUILayout.BeginHorizontal();
            GUILayout.Label("Городская сводка",title);
            GUILayout.FlexibleSpace();
            GUILayout.Label($"День {(8+city.Turn)/24+1}   {city.Hour:00}:00",heading);
            speed=GUILayout.Toolbar(speed,Times,GUILayout.Width(156),GUILayout.Height(28));
            if(GUILayout.Button("+1 ч",GUILayout.Width(55),GUILayout.Height(28))){speed=0;credit=0;city.Step();}
            GUILayout.EndHorizontal();
            int next=GUILayout.Toolbar(tab,Tabs,GUILayout.Height(32));
            if(next!=tab){tab=next;scroll=Vector2.zero;}
            scroll=GUILayout.BeginScrollView(scroll);
            GUILayout.Space(8);
            switch(tab){case 0: Overview(); break;case 1: Groups(); break;case 2: Residents(); break;default: Knowledge();break;}
            GUILayout.EndScrollView();GUILayout.EndArea();
            tooltip.DrawTooltip(w,h);
            GUI.matrix=matrix;
        }

        void Overview()
        {
            var t=city.Last;
            GUILayout.Label($"{city.Residents.Length:N0} жителей   ·   40 групп   ·   5 организаций",heading);
            if(t.turn==0){GUILayout.Label("Первый отчёт появится через игровой час.",small);return;}
            GUILayout.Label($"Последний час   ·   работают {t.working}   ·   спят {t.sleeping}   ·   прочие занятия {city.Residents.Length-t.working-t.sleeping}",small);
            GUILayout.Space(7);
            GUILayout.Label($"Продовольствие   {t.food:N0} порций     выпуск +{t.madeFood:N1}    съедено −{t.usedFood:N1}    потери −{t.spoiled:N1}",small);
            GUILayout.Label($"Энергия   {t.energy:N0} кВт·ч     выработка +{t.madeEnergy:N1}    расход −{t.usedEnergy:N1}",small);
            GUILayout.Label($"Расчёты   {t.turnover:N1} монет за час     касса организаций {city.Treasury:N0}",small);
            GUILayout.Label($"Автобусы   {t.riding} / {t.seats} мест     не уехали автобусом {t.waiting}",small);
            GUILayout.Space(10);
            GUILayout.Label("Динамика города",heading);
            series=GUILayout.Toolbar(series,new[]{"Работают","Спят","Запас еды","Запас энергии","Оборот","Пассажиры"});
            var history=city.History;
            var line=new float[history.Count];
            for(int i=0;i<line.Length;i++)
            {
                var x=history[i];
                line[i]=(float)(series switch {0=>x.working,1=>x.sleeping,2=>x.food,3=>x.energy,4=>x.turnover,_=>x.riding});
            }
            string[] units={"чел.","чел.","порций","кВт·ч","монет/ч","чел."};
            CityChart.Draw(line,null,$"{history[0].turn} ч",$"{city.Turn} ч","Время, ч",i=>$"Час {history[i].turn}: {line[i]:N1} {units[series]}",false);
            GUILayout.Label("Работы организаций за час",heading);
            for(int i=0;i<t.jobs.Length;i++)
                if(GUILayout.Button(CompanyReport(i,t.jobs[i])))
                {axis=1;group=i;otherAxis=0;Invalidate();tab=1;scroll=Vector2.zero;}
        }

        string CompanyReport(int i,int working)
        {
            var company=city.Companies[i];
            var order=company.ShiftOrder;
            string assignment=order==null ? company.Service : $"{order.Activity.Name} · {order.Total-order.Remaining}/{order.Total} чел.·ч";
            return $"{groups[1][i]}   ·   {assignment}   ·   на смене {working}";
        }

        void Invalidate(){dirty=true;feedback=null;rosterPage=0;}

        void Selector(bool secondary)
        {
            int a=secondary?otherAxis:axis, g=secondary?otherGroup:group;
            int newAxis=GUILayout.SelectionGrid(a,axes,5);
            if(newAxis!=a){a=newAxis;g=0;Invalidate();}
            if(a>0)
            {
                int next=GUILayout.Toolbar(g,groups[a]);
                if(next!=g){g=next;Invalidate();}
            }
            if(secondary){otherAxis=a;otherGroup=g;}else{axis=a;group=g;}
        }

        void Refresh()
        {
            if(!dirty && lastTurn==city.Turn)return;
            bool rebuild=dirty;
            if(rebuild)
            {
                members.Clear();
                Array.Clear(theory,0,theory.Length);
                var means=new Dictionary<double,int>();
                foreach(var p in city.Residents)
                    if(city.Matches(p,axis-1,group,otherAxis-1,otherGroup))
                    {
                        members.Add(p);
                        double mean=p.Mean(skill);
                        means.TryGetValue(mean,out int count);means[mean]=count+1;
                    }
                foreach(var pair in means)
                {
                    var normal=new ParameterDistribution(DistributionKind.Normal,(float)pair.Key,city.Design.skills[skill].deviation);
                    double lower=0;
                    for(int i=0;i<theory.Length;i++)
                    {
                        double upper=i==theory.Length-1?1:normal.ProbabilityBelow((i+1)*10d/theory.Length);
                        theory[i]+=(float)((upper-lower)*pair.Value/members.Count);
                        lower=upper;
                    }
                }
            }
            Array.Clear(observed,0,observed.Length);observations=0;
            foreach(var p in members)
                if(p.Read(skill,out var v,out var start,out _))
                {
                    int bin=Mathf.Clamp((int)((initial==0?v:start)*observed.Length/10),0,observed.Length-1);
                    observed[bin]++;observations++;
                }
            if(observations>0)for(int i=0;i<observed.Length;i++)observed[i]/=observations;
            lastTurn=city.Turn;dirty=false;
        }

        bool intersect;
        void Groups()
        {
            GUILayout.Label("Выбор населения",heading);Selector(false);
            bool enabled=GUILayout.Toggle(intersect,"Пересечь со второй группой");
            if(enabled!=intersect){intersect=enabled;otherAxis=0;Invalidate();}
            if(intersect)Selector(true);
            int next=GUILayout.Toolbar(skill,skills);
            if(next!=skill){skill=next;Invalidate();}
            int mode=GUILayout.Toolbar(initial,new[]{"Текущие измерения","На старте города"});
            if(initial!=mode){initial=mode;lastTurn=-1;}
            Refresh();
            GUILayout.Label($"{skills[skill]}   ·   в выборке {members.Count}   ·   известно {observations}",heading);
            GUILayout.Label($"Золотая линия — исходная модель. Синие столбцы — измеренная доля в интервале. σ внутри одного сочетания групп: {city.Design.skills[skill].deviation:0.##}.",small);
            CityChart.Draw(theory,observed,"0","10","Значение",i=>$"{i*.5:0.#}–{(i+1)*.5:0.#}  ·  модель {theory[i]:P1}, измерено {observed[i]:P1}",true);
            GUILayout.Label("Уточнить сведения в выборке",heading);
            scope=GUILayout.Toolbar(scope,new[]{skills[skill],"Все параметры"});
            quantity=GUILayout.Toolbar(quantity,new[]{"10 жителей","100 жителей","Вся выборка"});
            if(GUILayout.Button("Уточнить недостающие значения",GUILayout.Height(28)))
            {
                int count=city.Refine(axis-1,group,otherAxis-1,otherGroup,scope==0?skill:-1,quantity==0?10:quantity==1?100:members.Count);
                feedback=$"Уточнено жителей: {count}.";lastTurn=-1;
            }
            if(feedback!=null)GUILayout.Label(feedback,small);
            if(members.Count>0 && GUILayout.Button("Посмотреть жителей выборки"))
            {tab=2;selected=members[0].Id;rosterPage=0;scroll=Vector2.zero;}
        }

        void Residents()
        {
            Refresh();
            if(members.Count==0){GUILayout.Label("В выбранном пересечении нет жителей.",small);return;}
            if(!members.Contains(city.Residents[selected]))selected=members[0].Id;
            GUILayout.BeginHorizontal();
            GUILayout.BeginVertical(GUILayout.Width(138));
            int pages=(members.Count+9)/10;
            GUILayout.BeginHorizontal();
            if(GUILayout.Button("‹") && rosterPage>0)selected=members[--rosterPage*10].Id;
            GUILayout.Label($"{rosterPage+1}/{pages}");
            if(GUILayout.Button("›") && rosterPage+1<pages)selected=members[++rosterPage*10].Id;
            GUILayout.EndHorizontal();
            for(int i=rosterPage*10;i<Math.Min(members.Count,rosterPage*10+10);i++)
                if(GUILayout.Toggle(selected==members[i].Id,members[i].Name,GUI.skin.button))selected=members[i].Id;
            GUILayout.EndVertical();GUILayout.Space(12);GUILayout.BeginVertical();
            var p=city.Residents[selected];
            GUILayout.Label(p.Name,title);
            GUILayout.Label($"{p.Activity}   ·   {p.Wallet:N1} монет",heading);
            GUILayout.Label($"Подъём {p.Wake:00}:00  →  {CitySimulation.Jobs[p.Groups[0]]} {(p.Wake+2)%24:00}:00  →  домой {(p.Wake+10)%24:00}:00",small);
            GUILayout.Space(5);GUILayout.Label("Параметры   ·   изменение за час",heading);
            for(int k=0;k<skills.Length;k++)
            {
                if(p.Read(k,out var v,out var start,out var delta))
                {
                    string target = city.Design.skills[k].kind == ParameterKind.Skill ? $" Уровень при регулярной практике: {p.TrainingTarget(k):0.00}." : "";
                    string tint = v < 3 ? "#ADBCC9" : v < 7 ? "#8FDACF" : "#F0CE88";
                    string trend = delta < 0 ? "#EEAC86" : "#8FDACF";
                    GUILayout.Label(new GUIContent($"{skills[k]}   <color={tint}>{v:0.00}</color>   <color={trend}>{delta:+0.0000;-0.0000;·}</color>",$"В начале: {start:0.00}. {target} Среднее для сочетания групп: {p.Mean(k):0.00}."),number);
                }
                else if(GUILayout.Button($"Уточнить · {skills[k]}",GUILayout.MaxWidth(230))){p.Request(k,city.Turn);lastTurn=-1;}
            }
            GUILayout.Label("Знания",heading);
            var names=new List<string>();
            for(int m=0;m<CitySimulation.Memes.Length;m++)if((p.Knowledge&(1<<m))!=0)names.Add(CitySimulation.Memes[m]);
            GUILayout.Label(string.Join("  ·  ",names),small);
            GUILayout.Label("Принадлежность",heading);
            for(int a=0;a<p.Groups.Length;a++)
                if(GUILayout.Button($"{axes[a+1]}   ·   {groups[a+1][p.Groups[a]]}",GUILayout.MaxWidth(330)))
                {axis=a+1;group=p.Groups[a];otherAxis=0;intersect=false;Invalidate();tab=1;scroll=Vector2.zero;}
            GUILayout.EndVertical();GUILayout.EndHorizontal();
        }

        int meme;
        void Knowledge()
        {
            string project=city.Project<CitySimulation.Memes.Length? $"{CitySimulation.Memes[city.Project]}   ·   {city.Research:N0} / {city.Target:N0}":"Программа завершена";
            GUILayout.Label("Исследование института",heading);GUILayout.Label(project,small);
            GUILayout.Label("Карта знаний   ·   линии ведут от предпосылок к применению",small);
            var r=GUILayoutUtility.GetRect(1,135,GUILayout.ExpandWidth(true));
            float width=(r.width-24)/4;
            Rect Node(int m)
            {
                int[] x={0,0,1,1,2,3},y={0,1,0,1,0,1};
                return new Rect(r.x+x[m]*(width+8),r.y+12+y[m]*60,width,44);
            }
            for(int m=0;m<6;m++)for(int j=0;j<m;j++)if((CitySimulation.Requires[m]&(1<<j))!=0)
                CityChart.Line(new Vector2(Node(j).xMax,Node(j).center.y),new Vector2(Node(m).x,Node(m).center.y),MetricBar.Teal);
            for(int m=0;m<6;m++)if(GUI.Toggle(Node(m),m==meme,CitySimulation.Memes[m],GUI.skin.button))meme=m;
            GUILayout.Label($"Носители · {CitySimulation.Memes[meme]}",heading);
            int[] known=new int[5],total=new int[5];
            foreach(var p in city.Residents){total[p.Groups[0]]++;if((p.Knowledge&(1<<meme))!=0)known[p.Groups[0]]++;}
            for(int i=0;i<5;i++)GUILayout.Label($"{groups[1][i]}   {known[i]} / {total[i]}   ·   {(total[i]==0?0:(float)known[i]/total[i]):P0}",small);
        }
    }
}
