#if UNITY_EDITOR
using System;
using System.Linq;
using UnityEngine;
using SaintAveline.Simulation;

namespace SaintAveline.Tools
{
    public sealed class PopulationViewer : MonoBehaviour
    {
        [SerializeField] private TextAsset _scenario;
        [SerializeField] private Texture2D _map;
        [SerializeField] private Texture2D _harbourDetail;

        private Scenario _data;
        private DayPlan _day;
        private Resident _selected;
        private double _time = 28200;
        private bool _running, _following;
        private int _speed = 2;
        private readonly int[] _rates = { 1, 10, 60, 600, 3600, 86400 };
        private MapDefinition _atlas;
        private float _worldSize => _atlas.world.size;
        private Vector2 _origin => new Vector2(_atlas.world.minX, _atlas.world.minZ);
        private Vector2 _overview => _origin + Vector2.one * (_worldSize / 2);
        private bool _typing;
        private Vector2 _center;
        private float _span;
        private Vector2 _scheduleScroll, _logScroll, _listScroll;
        private string _search = "", _error;
        private GUIStyle _label;
        private readonly Color _ink = new Color32(13,24,34,255);
        private readonly Color _panel = new Color32(22,37,49,255);
        private readonly Color _dim = new Color32(159,183,193,255);
        private readonly Color _gold = new Color32(255,204,112,255);
        private readonly Color[] _colors =
        {
            new Color32(255,204,112,255),new Color32(253,143,155,255),new Color32(88,225,221,255),
            new Color32(193,167,255,255),new Color32(169,225,116,255)
        };

        private void Awake()
        {
            try
            {
                _atlas = MapDefinition.Read();
                _center = _overview;
                _span = _worldSize;
                _data = JsonUtility.FromJson<Scenario>(_scenario.text);
                _day = new DayPlan(_data);
                _selected = _data.residents[0];
                _scheduleScroll.y = 100;
            }
            catch (Exception e)
            {
                _error = e.Message;
                Debug.LogException(e);
            }
        }

        private void Update()
        {
            if (!_typing)
            {
                var direction = new Vector2(
                    (Input.GetKey(KeyCode.D) ? 1 : 0) - (Input.GetKey(KeyCode.A) ? 1 : 0),
                    (Input.GetKey(KeyCode.W) ? 1 : 0) - (Input.GetKey(KeyCode.S) ? 1 : 0));
                if (direction != Vector2.zero)
                {
                    Pan(direction.normalized * (_span * .72f * Time.unscaledDeltaTime));
                }
            }
            if (_running)
            {
                _time = Math.Min(DayPlan.End,_time+Time.unscaledDeltaTime*_rates[_speed]);
                _running = _time < DayPlan.End;
            }
        }

        private static string Clock(double seconds)
        {
            return $"{(int)seconds/3600:00}:{(int)seconds/60%60:00}";
        }

        private void Seek(double seconds)
        {
            _running = false;
            _time = seconds;
            _logScroll = Vector2.zero;
            var steps = _day.Plans[_selected];
            _scheduleScroll.y = Mathf.Max(0,steps.IndexOf(_day.Current(_selected,_time))-2)*34;
        }

        private Vector2 Position(Resident person)
        {
            var s = _day.Current(person,_time);
            return Vector2.Lerp(new Vector2(s.From.x,s.From.z),new Vector2(s.To.x,s.To.z),(float)s.Progress(_time));
        }

        private static void Fill(Rect area,Color color)
        {
            GUI.color = color;
            GUI.DrawTexture(area,Texture2D.whiteTexture);
            GUI.color = Color.white;
        }

        private void Text(Rect area,string text,Color color,int size=14,bool bold=false,bool center=false)
        {
            _label.fontSize = size;
            _label.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
            _label.alignment = center ? TextAnchor.MiddleCenter : TextAnchor.MiddleLeft;
            _label.normal.textColor = color;
            GUI.Label(area,text,_label);
        }

        private bool Button(Rect area,string text,bool active=false)
        {
            bool hover = area.Contains(Event.current.mousePosition);
            Fill(area,active ? _gold : hover ? new Color32(65,90,105,255) : new Color32(39,59,73,255));
            Text(area,text,active ? _ink : Color.white,13,true,true);
            return GUI.Button(area,GUIContent.none,GUIStyle.none);
        }

        private void OnGUI()
        {
            if (_error != null)
            {
                GUI.Label(new Rect(20,20,900,80),_error);
                return;
            }
            _label ??= new GUIStyle(GUI.skin.label);
            float scale = Mathf.Min(Screen.width/1280f,Screen.height/720f);
            var original = GUI.matrix;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale,scale,1));
            float w = Screen.width/scale;
            float h = Screen.height/scale;
            Fill(new Rect(0,0,w,h),_ink);
            Text(new Rect(20,8,230,24),"SAINT AVELINE",Color.white,19,true);
            Text(new Rect(20,32,230,18),"POPULATION   /   TUESDAY",_dim,11,true);
            Text(new Rect(264,9,150,40),Clock(_time)+$":{(int)_time%60:00}",_gold,26,true);
            if (Button(new Rect(418,13,77,34),_running ? "Pause" : "Play",true))
            {
                if (_time >= DayPlan.End)
                {
                    Seek(0);
                }
                _running = !_running;
                _logScroll = Vector2.zero;
            }
            if (Button(new Rect(502,13,97,34),"Next event"))
            {
                Seek(_day.Next(_time));
            }
            if (Button(new Rect(606,13,74,34),"Reset"))
            {
                Seek(0);
            }
            for (int i=0;i<_rates.Length;i++)
            {
                if (Button(new Rect(w-525+i*85,13,79,34),_rates[i]+"×",i==_speed))
                {
                    _speed=i;
                }
            }
            Residents(h);
            Map(new Rect(258,62,w-600,h-300));
            Inspector(w,h);
            Log(w,h);
            Timeline(w,h);
            _typing = GUI.GetNameOfFocusedControl() == "ResidentSearch";
            GUI.matrix = original;
        }

        private void Residents(float h)
        {
            Fill(new Rect(12,62,236,h-160),_panel);
            Text(new Rect(27,72,200,24),"RESIDENTS    /    "+_data.residents.Length,_dim,12,true);
            GUI.SetNextControlName("ResidentSearch");
            _search = GUI.TextField(new Rect(27,104,205,25),_search);
            if (_search.Length==0)
            {
                Text(new Rect(32,104,195,25),"Search name or role",_dim,12);
            }
            var matches = _data.residents.Where(r => (r.name+" "+r.role).IndexOf(_search,StringComparison.OrdinalIgnoreCase)>=0).ToArray();
            _listScroll = GUI.BeginScrollView(new Rect(17,138,227,h-248),_listScroll,new Rect(0,0,206,matches.Length*73));
            for (int i=0;i<matches.Length;i++)
            {
                var r = matches[i];
                var rect = new Rect(0,i*73,206,69);
                if (r==_selected)
                {
                    Fill(rect,_ink);
                }
                Fill(new Rect(3,rect.y+10,4,49),_colors[Array.IndexOf(_data.residents,r)%_colors.Length]);
                Text(new Rect(14,rect.y+3,190,22),r.name,Color.white,15,true);
                Text(new Rect(14,rect.y+24,190,19),r.role,_dim,12);
                Text(new Rect(14,rect.y+42,190,21),_day.Current(r,_time).Activity,_gold,13);
                if (GUI.Button(rect,GUIContent.none,GUIStyle.none))
                {
                    _selected=r;
                    _following=true;
                    _scheduleScroll.y=0;
                }
            }
            GUI.EndScrollView();
        }

        private void Pan(Vector2 offset)
        {
            _following = false;
            _center = Vector2.Max(_origin, Vector2.Min(_origin + Vector2.one * _worldSize, _center + offset));
        }

        private void Zoom(float factor, Vector2 anchor)
        {
            float next = Mathf.Clamp(_span * factor, 90f, _worldSize);
            if (!_following)
            {
                Pan(anchor * (_span - next));
            }
            _span = next;
            if (_span >= _worldSize && !_following)
            {
                _center = _overview;
            }
        }

        private Vector2[] _markerPositions = Array.Empty<Vector2>();
        private readonly System.Collections.Generic.List<int> _hovered = new System.Collections.Generic.List<int>();

        private void DrawResidents(Rect frame, Event e)
        {
            var people = _data.residents;
            _hovered.Clear();
            int nearest = -1;
            float best = float.PositiveInfinity;
            bool overToolbar = e.mousePosition.y < 44 && (e.mousePosition.x < 180 || e.mousePosition.x > frame.width-90);
            bool interactive = !overToolbar && frame.Contains(e.mousePosition) && GUIUtility.hotControl == 0;
            int selected = Array.IndexOf(people, _selected);

            // AI: Paint the selected resident last, without changing anyone's projected location.
            for (int pass = 0; pass <= people.Length; pass++)
            {
                if (pass == selected)
                {
                    continue;
                }
                int i = pass == people.Length ? selected : pass;
                var point = _markerPositions[i];
                if (!frame.Contains(point))
                {
                    continue;
                }
                float spacing = 32;
                for (int j = 0; j < people.Length; j++)
                {
                    if (j != i)
                    {
                        var delta = _markerPositions[j] - point;
                        spacing = Mathf.Min(spacing, Mathf.Max(Mathf.Abs(delta.x), Mathf.Abs(delta.y)));
                    }
                }
                float size = Mathf.Clamp(Mathf.Min(spacing - 4, 22000f / _span), 6, 22);
                float radius = size / 2;
                float border = i == selected ? 2 : 1;
                var rect = new Rect(point.x-radius, point.y-radius, size, size);
                var edge = new Rect(rect.x-border, rect.y-border, size+2*border, size+2*border);
                GUI.DrawTexture(edge, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0,
                    i == selected ? Color.white : _ink, 0, size);
                GUI.DrawTexture(rect, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0,
                    _colors[i % _colors.Length], 0, size);
                if (size >= 16)
                {
                    Text(rect, people[i].name.Substring(0,1), _ink, Mathf.RoundToInt(size*.62f), true, true);
                }
                float distance = Vector2.Distance(point, e.mousePosition);
                if (interactive && distance <= Mathf.Max(7, radius+border) && distance < best)
                {
                    best = distance;
                    nearest = i;
                }
            }
            if (nearest < 0)
            {
                return;
            }
            for (int i = 0; i < people.Length; i++)
            {
                if (Vector2.Distance(_markerPositions[i], _markerPositions[nearest]) < 5)
                {
                    _hovered.Add(i);
                }
            }
            int current = _hovered.IndexOf(selected);
            if (e.type == EventType.MouseDown && e.button == 0)
            {
                int next = current < 0 ? nearest : _hovered[(current+1)%_hovered.Count];
                _selected = people[next];
                _scheduleScroll.y = Mathf.Max(0, _day.Plans[_selected].IndexOf(_day.Current(_selected,_time))-2)*34;
                e.Use();
            }
        }

        private void DrawHover(Rect frame, Vector2 mouse)
        {
            if (_hovered.Count == 0)
            {
                return;
            }
            const float width = 294;
            float height = 12 + 49*_hovered.Count + (_hovered.Count > 1 ? 21 : 0);
            float x = mouse.x + width + 18 < frame.width ? mouse.x+14 : mouse.x-width-14;
            float y = Mathf.Clamp(mouse.y-16, 5, frame.height-height-5);
            Fill(new Rect(x,y,width,height),_ink);
            foreach (int i in _hovered)
            {
                var person = _data.residents[i];
                var activity = _day.Current(person,_time);
                var color = _colors[i%_colors.Length];
                Fill(new Rect(x+9,y+10,3,37),color);
                Text(new Rect(x+19,y+6,width-22,22),person.name+"  ·  "+person.role,color,14,true);
                string location = activity.From == activity.To ? "at " : "to ";
                Text(new Rect(x+19,y+27,width-22,21),activity.Activity+"  ·  "+location+activity.To.name,Color.white,12);
                y += 49;
            }
            if (_hovered.Count > 1)
            {
                Text(new Rect(x+19,y+6,width-22,20),"Click to cycle through nearby residents",_dim,12);
            }
        }

        private void Map(Rect area)
        {
            if (_following)
            {
                _center=Position(_selected);
            }
            var e=Event.current;
            float unit=Mathf.Min(area.width,area.height)/_span;
            Vector2 Project(Vector2 v) => area.size*.5f + Vector2.Scale(v-_center,new Vector2(unit,-unit));
            if (e.type == EventType.MouseDown && area.Contains(e.mousePosition))
            {
                GUI.FocusControl(null);
            }
            GUI.BeginGroup(area);
            var frame=new Rect(Vector2.zero,area.size);
            int drag = GUIUtility.GetControlID(FocusType.Passive);
            Fill(frame,new Color32(17,41,55,255));
            GUI.DrawTexture(new Rect(Project(_origin + Vector2.up * _worldSize), Vector2.one * (_worldSize * unit)), _map);
            if (_harbourDetail && _span < 2200)
            {
                GUI.color = new Color(1,1,1,Mathf.InverseLerp(2200,1200,_span));
                GUI.DrawTexture(new Rect(Project(new Vector2(_atlas.harbour.minX, _atlas.harbour.minZ + _atlas.harbour.size)),Vector2.one*(_atlas.harbour.size*unit)),_harbourDetail);
                GUI.color = Color.white;
            }
            var step=_day.Current(_selected,_time);
            if (step.From!=step.To)
            {
                var a=Project(new Vector2(step.From.x,step.From.z));
                var b=Project(new Vector2(step.To.x,step.To.z));
                int count=Mathf.CeilToInt(Vector2.Distance(a,b)/9);
                for (int i=0;i<count;i++)
                {
                    Fill(new Rect(Vector2.Lerp(a,b,(float)i/count),Vector2.one*3),_gold);
                }
            }
            if (_markerPositions.Length != _data.residents.Length)
            {
                _markerPositions = new Vector2[_data.residents.Length];
            }
            for (int i = 0; i < _markerPositions.Length; i++)
            {
                _markerPositions[i] = Project(Position(_data.residents[i]));
            }
            foreach (var place in _data.places)
            {
                var pos=Project(new Vector2(place.x,place.z));
                if (_span > 2400)
                {
                    continue;
                }
                Fill(new Rect(pos.x-3,pos.y-3,6,6),_dim);
                if (place==step.To || _span<520 || Vector2.Distance(pos,e.mousePosition)<12)
                {
                    float width=place.name.Length*7+16;
                    Fill(new Rect(pos.x-width/2,pos.y+16,width,21),_ink);
                    Text(new Rect(pos.x-width/2,pos.y+16,width,21),place.name,Color.white,12,false,true);
                }
            }
            DrawResidents(frame,e);
            if (Button(new Rect(12,12,87,29),"Overview"))
            {
                _following=false;
                _center=_overview;
                _span=_worldSize;
            }
            if (Button(new Rect(105,12,72,29),"Follow",_following))
            {
                _following=!_following;
            }
            if (Button(new Rect(area.width-85,12,32,29),"−"))
            {
                Zoom(1.5f, Vector2.zero);
            }
            if (Button(new Rect(area.width-47,12,32,29),"+"))
            {
                Zoom(1f / 1.5f, Vector2.zero);
            }
            Text(new Rect(12,area.height-28,350,23),"WASD or drag to pan   /   Scroll to zoom",Color.white,12,true);
            if (frame.Contains(e.mousePosition) && e.type == EventType.ScrollWheel)
            {
                var anchor = Vector2.Scale(e.mousePosition - frame.center, new Vector2(1,-1)) / Mathf.Min(area.width,area.height);
                Zoom(Mathf.Pow(1.12f,e.delta.y),anchor);
                e.Use();
            }
            if (e.type == EventType.MouseDown && frame.Contains(e.mousePosition) && (e.button == 0 || e.button == 2))
            {
                GUIUtility.hotControl = drag;
                e.Use();
            }
            if (GUIUtility.hotControl == drag)
            {
                if (e.type == EventType.MouseDrag)
                {
                    Pan(Vector2.Scale(e.delta,new Vector2(-1,1))/unit);
                    e.Use();
                }
                else if (e.type == EventType.MouseUp)
                {
                    GUIUtility.hotControl = 0;
                    e.Use();
                }
            }
            DrawHover(frame,e.mousePosition);
            GUI.EndGroup();
        }

        private void Inspector(float w,float h)
        {
            float x=w-332;
            Fill(new Rect(x,62,320,h-160),_panel);
            var s=_day.Current(_selected,_time);
            Text(new Rect(x+14,74,290,28),_selected.name,Color.white,20,true);
            Text(new Rect(x+14,105,292,21),s.Activity,_gold,16,true);
            Text(new Rect(x+14,130,292,21),(s.To==s.From ? "At " : "To ")+s.To.name+"   /   "+Clock(s.Finish),Color.white);
            var p=Position(_selected);
            Text(new Rect(x+14,154,292,20),$"X  {p.x:F0}      Z  {p.y:F0}      /      {_selected.role}",_dim,12);
            Text(new Rect(x+14,187,290,22),"ROUTINE    /    CLICK TO SEEK",_dim,12,true);
            var steps=_day.Plans[_selected];
            _scheduleScroll=GUI.BeginScrollView(new Rect(x+8,215,304,h-324),_scheduleScroll,new Rect(0,0,280,34*steps.Count));
            for (int i=0;i<steps.Count;i++)
            {
                var row=steps[i];
                var rect=new Rect(0,i*34,280,33);
                if (row==s)
                {
                    Fill(rect,_ink);
                }
                Text(new Rect(6,i*34,55,33),Clock(row.Start),row==s?_gold:_dim,13,true);
                Text(new Rect(66,i*34,213,33),row.Activity,row==s?_gold:row.Start<_time?_dim:Color.white);
                if (GUI.Button(rect,GUIContent.none,GUIStyle.none))
                {
                    Seek(row.Start);
                    _following=true;
                }
            }
            GUI.EndScrollView();
        }

        private void Log(float w,float h)
        {
            float width=w-600;
            Fill(new Rect(258,h-228,width,130),_panel);
            Text(new Rect(272,h-222,350,20),"EVENT LOG    /    NEWEST FIRST",_dim,12,true);
            int last=_day.Events.FindLastIndex(s=>s.Start<=_time);
            _logScroll=GUI.BeginScrollView(new Rect(272,h-199,width-25,94),_logScroll,new Rect(0,0,width-50,(last+1)*23));
            for (int i=(int)(_logScroll.y/23);i<=last && i<_logScroll.y/23+5;i++)
            {
                var item=_day.Events[last-i];
                Text(new Rect(0,i*23,56,23),Clock(item.Start),_gold,13);
                Text(new Rect(61,i*23,145,23),item.Person.name,Color.white,13,true);
                Text(new Rect(209,i*23,width-260,23),item.Activity+"   /   "+item.To.name,_dim,13);
            }
            GUI.EndScrollView();
        }

        private void Timeline(float w,float h)
        {
            float span=w-104;
            foreach (var item in _day.Plans[_selected])
            {
                Fill(new Rect(52+span*item.Start/DayPlan.End,h-83,2,10),_gold);
            }
            var current=(float)_time;
            var value=GUI.HorizontalSlider(new Rect(46,h-68,span+12,22),current,0,DayPlan.End);
            if (value!=current)
            {
                Seek(value);
            }
            for (int i=0;i<=24;i+=2)
            {
                Text(new Rect(22+span*i/24,h-45,60,25),$"{i:00}:00",_dim,13,true,true);
            }
        }
    }
}
#endif
