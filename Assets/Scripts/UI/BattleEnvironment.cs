using UnityEngine;
using UnityEngine.UI;

namespace ElementCorridor
{
    /// <summary>Layered, faceted landscapes sharing the actors' low-poly visual language.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public class BattleEnvironment : MaskableGraphic
    {
        public EnemyFaction Faction { get; private set; }
        public bool BossRoom { get; private set; }
        bool _initialized;
        float _nextFrame;
        Color _accent;
        VertexHelper _mesh;
        float _width, _height;

        public void SetWorld(WorldConfig world, bool bossRoom)
        {
            var faction = world != null ? world.faction : EnemyFaction.Fire;
            if (_initialized && Faction == faction && BossRoom == bossRoom) return;
            _initialized = true;
            Faction = faction;
            BossRoom = bossRoom;
            _accent = EnemyMeta.FactionColor(faction);
            raycastTarget = false;
            SetVerticesDirty();
        }

        protected override void Awake()
        {
            base.Awake();
            raycastTarget = false;
            SetWorld(null, false);
        }

        void Update()
        {
            if (Time.unscaledTime < _nextFrame) return;
            _nextFrame = Time.unscaledTime + 0.05f;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            _mesh = vh;
            var rect = rectTransform.rect;
            _width = rect.width;
            _height = rect.height;
            // Muted upper sky, lighter horizon, dark lower hand zone.
            Color sky = Color.Lerp(new Color(.025f, .045f, .085f), _accent, .13f);
            Color horizon = Color.Lerp(new Color(.075f, .115f, .17f), _accent, .23f);
            Quad(0, 0, 1, 1, sky, horizon);
            Disk(.72f, .74f, .12f, WithAlpha(_accent, .045f), 24);
            Disk(.72f, .74f, .083f, WithAlpha(_accent, .075f), 24);
            if (Faction == EnemyFaction.Dark)
            {
                Disk(.72f, .77f, .064f, Color.Lerp(_accent, Color.white, .35f), 32);
                Disk(.733f, .785f, .059f, sky, 32);
            }
            else if (Faction == EnemyFaction.Wind)
                Disk(.72f, .77f, .043f, Color.Lerp(_accent, Color.white, .45f), 24);
            // Three ridge planes: intentionally deterministic (never consume gameplay RNG).
            for (int layer = 0; layer < 3; layer++)
            {
                float baseline = .43f - layer * .055f;
                var c = Color.Lerp(horizon, new Color(.025f, .045f, .07f), .28f + layer * .21f);
                for (int i = 0; i < 13; i++)
                {
                    float x = i / 12f;
                    float peak = baseline + .11f + Hash(i + layer * 17) * (.16f - layer * .025f);
                    Poly(c, new Vector2(x - .085f, baseline), new Vector2(x - .035f, peak - .045f),
                        new Vector2(x + .018f, peak), new Vector2(x + .095f, baseline));
                    Triangle(new Vector2(x + .018f, peak), new Vector2(x + .095f, baseline),
                        new Vector2(x + .025f, baseline), Color.Lerp(c, _accent, .08f));
                }
            }
            switch (Faction)
            {
                case EnemyFaction.Fire: Volcano(); break;
                case EnemyFaction.Water: TidalRuins(); break;
                case EnemyFaction.Thunder: Storm(); break;
                case EnemyFaction.Wind: WindIslands(); break;
                case EnemyFaction.Rock: RockSanctuary(); break;
                case EnemyFaction.Dark: DarkSanctum(); break;
            }
            // Perspective stone battlefield, shared across all six worlds.
            var floor = Color.Lerp(new Color(.055f, .075f, .105f), _accent, .07f);
            Quad(0, 0, 1, .40f, new Color(.018f, .029f, .052f), floor);
            for (int i = 0; i < 9; i++)
            {
                float x = i / 8f;
                Triangle(new Vector2(.5f + (x - .5f) * .35f, .40f), new Vector2(x, .02f),
                    new Vector2(x + .055f, .02f), WithAlpha(_accent, .023f));
            }
            for (int i = 0; i < 5; i++)
            {
                float y = .08f + i * .065f;
                Quad(0, y, 1, y + .0012f, WithAlpha(_accent, .055f), WithAlpha(_accent, .055f));
            }
            GroundMotifs();
            // Foreground framing keeps the center open for combat silhouettes.
            Rock(.025f, .29f, .06f, .13f, Color.Lerp(floor, Color.black, .18f));
            Rock(.975f, .30f, .075f, .17f, Color.Lerp(floor, Color.black, .18f));
            Particles();
            // Soft, translucent HUD backing, without hiding the environment.
            Quad(0, .84f, 1, 1, new Color(.015f, .025f, .045f, 0), new Color(.015f, .025f, .045f, .72f));
            Quad(0, 0, 1, .23f, new Color(.012f, .021f, .038f, .96f), new Color(.012f, .021f, .038f, 0));
            _mesh = null;
        }

        void Volcano()
        {
            Color basalt = new Color(.13f, .10f, .115f);
            Poly(basalt, new Vector2(.29f,.42f),new Vector2(.36f,.65f),new Vector2(.405f,.75f),
                new Vector2(.44f,.72f),new Vector2(.47f,.74f),new Vector2(.55f,.42f));
            Triangle(new Vector2(.44f,.72f),new Vector2(.47f,.74f),new Vector2(.55f,.42f),new Color(.24f,.12f,.12f));
            Line(.405f,.744f,.442f,.72f,.004f,WithAlpha(_accent,.85f));
            Line(.442f,.72f,.47f,.736f,.004f,WithAlpha(_accent,.85f));
            Line(.442f,.72f,.427f,.61f,.003f,_accent);
            Line(.427f,.61f,.455f,.49f,.002f,WithAlpha(_accent,.7f));
            for(int i=0;i<4;i++) Disk(.44f-i*.014f,.78f+i*.025f,.025f+i*.01f,new Color(.10f,.09f,.12f,.65f),9);
            for(int i=0;i<6;i++) Crystal(.08f+i*.17f,.39f,.027f,.06f,Color.Lerp(basalt,_accent,.22f));
        }
        void TidalRuins()
        {
            for(int i=0;i<7;i++)
            {
                float y=.42f+i*.012f;
                Quad(.02f,y,.99f,y+.0025f,WithAlpha(_accent,.09f),WithAlpha(_accent,.09f));
            }
            Pillar(.13f,.40f,.043f,.27f); Pillar(.23f,.42f,.035f,.20f);
            Pillar(.85f,.42f,.042f,.30f); Pillar(.94f,.40f,.033f,.19f);
            Line(.13f,.68f,.23f,.635f,.008f,Color.Lerp(_accent,Color.gray,.8f));
            for(int i=0;i<6;i++) Crystal(.34f+i*.09f,.40f,.013f,.035f,WithAlpha(_accent,.45f));
        }
        void Storm()
        {
            for(int i=0;i<3;i++)
            {
                float x=.16f+i*.32f;
                Pillar(x,.40f,.025f,.26f+(i%2)*.07f);
                Crystal(x,.70f+(i%2)*.07f,.021f,.043f,Color.Lerp(_accent,Color.white,.4f));
            }
            var c=WithAlpha(Color.Lerp(_accent,Color.white,.6f),.65f);
            Line(.45f,.96f,.42f,.87f,.002f,c); Line(.42f,.87f,.46f,.89f,.002f,c);
            Line(.46f,.89f,.435f,.78f,.002f,c);
            for(int i=0;i<5;i++) Rock(.1f+i*.21f,.42f,.045f,.08f,Color.Lerp(_accent,Color.black,.8f));
        }
        void WindIslands()
        {
            for(int i=0;i<5;i++)
            {
                float x=.10f+i*.205f, y=.50f+(i%2)*.15f;
                Poly(new Color(.105f,.22f,.21f),new Vector2(x-.065f,y),new Vector2(x+.06f,y),new Vector2(x+.01f,y-.09f));
                Poly(new Color(.19f,.35f,.29f),new Vector2(x-.065f,y),new Vector2(x-.015f,y+.017f),new Vector2(x+.06f,y),new Vector2(x+.01f,y-.012f));
                Tree(x,y,.08f);
            }
            for(int i=0;i<4;i++) Line(.32f,.62f+i*.022f,.61f,.64f+i*.022f,.0012f,WithAlpha(_accent,.13f));
        }
        void RockSanctuary()
        {
            for(int i=0;i<7;i++)
            {
                float x=.07f+i*.145f;
                Rock(x,.40f,.05f,.16f+Hash(i+90)*.2f,Color.Lerp(new Color(.22f,.20f,.16f),_accent,.10f));
                Crystal(x+.016f,.43f,.014f,.065f,Color.Lerp(_accent,Color.white,.15f));
            }
            Pillar(.36f,.41f,.026f,.23f); Pillar(.60f,.41f,.026f,.23f);
            Quad(.345f,.635f,.615f,.66f,new Color(.25f,.23f,.19f),new Color(.33f,.29f,.22f));
        }
        void DarkSanctum()
        {
            for(int i=0;i<6;i++)
            {
                float x=.08f+i*.175f;
                Pillar(x,.40f,.026f,.22f+Hash(i+40)*.12f);
                Crystal(x,.65f+Hash(i+40)*.12f,.018f,.063f,Color.Lerp(_accent,Color.black,.48f));
            }
            for(int i=0;i<4;i++)
            {
                float x=.27f+i*.15f;
                Line(x,.46f,x+.02f,.59f,.001f,WithAlpha(_accent,.3f));
            }
        }
        void GroundMotifs()
        {
            if(Faction==EnemyFaction.Fire)
            {
                for(int i=0;i<5;i++)
                {
                    float x=.17f+i*.16f;
                    Line(x,.37f,x+.025f,.33f,.0015f,WithAlpha(_accent,.45f));
                    Line(x+.025f,.33f,x-.012f,.29f,.001f,WithAlpha(_accent,.35f));
                }
            }
            else if(Faction==EnemyFaction.Water)
                for(int i=0;i<5;i++) Quad(.1f+i*.18f,.33f,.20f+i*.18f,.334f,WithAlpha(_accent,.18f),WithAlpha(_accent,.18f));
            else
                for(int i=0;i<7;i++)
                {
                    float x=.09f+i*.145f;
                    Line(x,.34f,x+.017f,.35f,.001f,WithAlpha(_accent,.28f));
                    Line(x+.017f,.35f,x+.034f,.34f,.001f,WithAlpha(_accent,.28f));
                }
            if(BossRoom)
            {
                // Broken ritual sigil behind the boss, clearly marking the final arena.
                for(int i=0;i<12;i++)
                {
                    float a=i*Mathf.PI/6, b=a+.32f;
                    Line(.72f+Mathf.Cos(a)*.14f,.41f+Mathf.Sin(a)*.026f,
                        .72f+Mathf.Cos(b)*.14f,.41f+Mathf.Sin(b)*.026f,.0014f,WithAlpha(_accent,.7f));
                }
            }
        }
        void Particles()
        {
            float t=Time.unscaledTime;
            for(int i=0;i<28;i++)
            {
                float seed=Hash(i+130), x=Hash(i+230), y=Mathf.Repeat(seed+t*(.009f+Hash(i+330)*.012f),1f);
                x+=Mathf.Sin(t*.35f+i*2)*.012f;
                var c=WithAlpha(Color.Lerp(_accent,Color.white,.25f),(.08f+seed*.26f)*Mathf.Sin(y*Mathf.PI));
                if(Faction==EnemyFaction.Water) y=.39f+y*.47f;
                if(Faction==EnemyFaction.Wind) { x=Mathf.Repeat(seed+t*.026f,1); y=.42f+Hash(i+56)*.48f; }
                float r=.0012f+seed*.0015f;
                Poly(c,new Vector2(x-r,y),new Vector2(x,y+r*1.7f),new Vector2(x+r,y),new Vector2(x,y-r*1.7f));
            }
        }
        void Pillar(float x,float y,float w,float h)
        {
            Color c=Color.Lerp(new Color(.12f,.15f,.19f),_accent,.09f);
            Quad(x-w/2,y,x+w/2,y+h,c,c);
            Quad(x,y,x+w/2,y+h,Color.Lerp(c,Color.black,.24f),Color.Lerp(c,Color.black,.24f));
            Quad(x-w*.7f,y+h-.012f,x+w*.7f,y+h+.005f,Color.Lerp(c,Color.white,.09f),Color.Lerp(c,Color.white,.09f));
            Line(x-.001f,y+h*.2f,x-.001f,y+h*.68f,.001f,WithAlpha(_accent,.4f));
        }
        void Tree(float x,float y,float h)
        {
            Line(x,y,x+.004f,y+h,.003f,new Color(.12f,.18f,.18f));
            Triangle(new Vector2(x-.025f,y+h*.3f),new Vector2(x+.003f,y+h),new Vector2(x+.03f,y+h*.3f),new Color(.13f,.29f,.24f));
            Triangle(new Vector2(x+.003f,y+h),new Vector2(x+.03f,y+h*.3f),new Vector2(x+.003f,y+h*.3f),new Color(.18f,.38f,.29f));
        }
        void Rock(float x,float y,float w,float h,Color c)
        {
            Poly(c,new Vector2(x-w,y),new Vector2(x-w*.7f,y+h*.6f),new Vector2(x-.1f*w,y+h),new Vector2(x+w*.65f,y+h*.8f),new Vector2(x+w,y));
            Triangle(new Vector2(x-.1f*w,y+h),new Vector2(x+w*.65f,y+h*.8f),new Vector2(x+w,y),Color.Lerp(c,Color.black,.22f));
        }
        void Crystal(float x,float y,float w,float h,Color c)
        {
            Poly(c,new Vector2(x-w,y+h*.35f),new Vector2(x,y+h),new Vector2(x+w,y+h*.3f),new Vector2(x,y));
            Triangle(new Vector2(x,y+h),new Vector2(x+w,y+h*.3f),new Vector2(x,y),Color.Lerp(c,Color.black,.3f));
        }
        static float Hash(int i) { return Mathf.Repeat(Mathf.Sin(i*127.1f+311.7f)*43758.5453f,1); }
        static Color WithAlpha(Color c,float alpha) { c.a=alpha;return c; }
        Vector3 Point(Vector2 p)
        {
            var r=rectTransform.rect;
            return new Vector3(r.xMin+p.x*_width,r.yMin+p.y*_height);
        }
        void Triangle(Vector2 a,Vector2 b,Vector2 c,Color color)
        {
            int i=_mesh.currentVertCount;
            _mesh.AddVert(Point(a),color,Vector2.zero); _mesh.AddVert(Point(b),color,Vector2.zero); _mesh.AddVert(Point(c),color,Vector2.zero);
            _mesh.AddTriangle(i,i+1,i+2);
        }
        void Poly(Color c,params Vector2[] points)
        {
            for(int i=1;i<points.Length-1;i++) Triangle(points[0],points[i],points[i+1],c);
        }
        void Quad(float x0,float y0,float x1,float y1,Color bottom,Color top)
        {
            int i=_mesh.currentVertCount;
            _mesh.AddVert(Point(new Vector2(x0,y0)),bottom,Vector2.zero);
            _mesh.AddVert(Point(new Vector2(x0,y1)),top,Vector2.zero);
            _mesh.AddVert(Point(new Vector2(x1,y1)),top,Vector2.zero);
            _mesh.AddVert(Point(new Vector2(x1,y0)),bottom,Vector2.zero);
            _mesh.AddTriangle(i,i+1,i+2);_mesh.AddTriangle(i,i+2,i+3);
        }
        void Line(float x0,float y0,float x1,float y1,float thickness,Color c)
        {
            var a=new Vector2(x0,y0);var b=new Vector2(x1,y1);
            var dir=(b-a).normalized;var n=new Vector2(-dir.y,dir.x)*thickness*.5f;
            Poly(c,a+n,b+n,b-n,a-n);
        }
        void Disk(float x,float y,float radius,Color c,int segments)
        {
            // Circles preserve aspect on wide battle canvases.
            float sx=_height/Mathf.Max(1,_width);
            for(int i=0;i<segments;i++)
            {
                float a=i*Mathf.PI*2/segments,b=(i+1)*Mathf.PI*2/segments;
                Triangle(new Vector2(x,y),new Vector2(x+Mathf.Cos(a)*radius*sx,y+Mathf.Sin(a)*radius),
                    new Vector2(x+Mathf.Cos(b)*radius*sx,y+Mathf.Sin(b)*radius),c);
            }
        }
    }
}
