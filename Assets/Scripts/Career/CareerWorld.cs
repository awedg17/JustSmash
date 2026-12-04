using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Edition = JustSmash.CareerCalendar.SavedEdition;
using Placement = JustSmash.LocalStanding.Placement;

namespace JustSmash
{
    // Opening roster and the home senior circuit. Opening results are saved, not replayed on load.
    [Serializable] public sealed class CareerWorld
    {
        public const int Version = 1;
        static readonly string[] Nations = "IDN MYS SGP THA VNM PHL CHN JPN KOR IND DNK SWE FIN GBR FRA DEU ESP NLD USA CAN BRA EGY AUS NZL TPE HKG PAK BGD SRI NEP KHM LAO ITA BEL CHE AUT POL CZE IRL TUR MEX PER ARG CHL ZAF NGA KEN FIJ".Split(' ');
        static readonly string[] OpeningIds = "bima tavi daru arga mika lino raka".Split(' ');
        static readonly string[] First = "Kian Aren Saka Hadi Rafi Emir Rian Niko Ardi Feri Adi Dani Raka Toma Danu Reno Aris Naren Bayu Rendi Jaro Eko Seno Reza Timo Nando Javi Kavi".Split(' ');
        static readonly string[] Last = "Maren Valen Danta Putra Aruna Surya Toran Naven Pradana Santosa Wijaya Daren Kusuma Wira Panca Satria Yuda Nala Senja Sagara Arta Tirta Sena Ranu Garda Seta Rimba Lazu Kala Loka".Split(' ');
        // Power, Speed, Stamina, Balance, then Smash/Clear/Drop/Net/Lift/Backhand/Serve.
        static readonly int[,] Caps = { {96,96,96,96,96,96,96,96,96,96,96}, {100,92,96,94,100,100,95,95,98,98,100}, {90,100,92,98,100,100,100,100,100,100,100}, {92,96,96,98,94,98,98,98,100,100,98}, {94,94,100,96,92,100,96,94,100,94,96} };
        static readonly int[] Low = {55,60,72,80,90}, High = {75,76,84,91,98};
        [Serializable] public sealed class Athlete
        {
            public string id, name, noc;
            public int group, birthYear, style;
            public int[] stats;
            internal double Strength => .20*stats[0]+.20*stats[1]+.20*stats[2]+.15*stats[3]+.25*(stats[4]+stats[5]+stats[6]+stats[7]+stats[8]+stats[9]+stats[10])/7.0;
        }
        [Serializable] public sealed class SavedGame { public int[] score; }
        [Serializable] public sealed class HomeOpen
        {
            public string id;
            public int firstDay;
            public string[] field;
            public SavedGame[] games;
            internal static HomeOpen Play(CareerWorld w, string id, int day, string[] entrants)
            {
                var meet = new HomeOpen { id = id, firstDay = day, field = entrants, games = new SavedGame[7] };
                var tree = new string[15]; Array.Copy(entrants, tree, 8);
                for (int i = 0; i < 7; i++)
                {
                    string a = tree[2*i], b = tree[2*i+1]; int[] score = null;
                    string winner = string.IsNullOrEmpty(a) ? b : a;
                    if (!string.IsNullOrEmpty(a) && !string.IsNullOrEmpty(b))
                    {
                        var m = NationalDraw.Simulate(CareerCalendar.Seed(w.owner + id + "/" + Number(i)), w.Strength(a), w.Strength(b));
                        score = m.GamePoints; winner = m.Winner == 0 ? a : b;
                    }
                    tree[8+i] = winner; meet.games[i] = new SavedGame { score = score };
                }
                return meet;
            }
            internal IEnumerable<Placement> Results(bool verify)
            {
                Require(field?.Length == 8 && games?.Length == 7);
                var tree = new string[15]; Array.Copy(field, tree, 8);
                for (int i = 0; i < 7; i++)
                {
                    string a = tree[i*2], b = tree[i*2+1]; Require(games[i] != null); int[] score = games[i].score;
                    if (string.IsNullOrEmpty(a) || string.IsNullOrEmpty(b))
                    { Require(score == null || score.Length == 0); tree[8+i] = string.IsNullOrEmpty(a) ? b : a; }
                    else
                    {
                        Require(score != null && (score.Length == 4 || score.Length == 6)); int side = score[score.Length-2] > score[score.Length-1] ? 0 : 1;
                        if (verify) NationalDraw.CheckScore(score, side);
                        tree[8+i] = side == 0 ? a : b;
                        yield return new Placement(side == 0 ? b : a, id, i < 4 ? "QF" : i < 6 ? "SF" : "F", i < 4 ? 18 : i < 6 ? 35 : 60, firstDay + (i < 4 ? 0 : i < 6 ? 1 : 2));
                    }
                }
                if (!string.IsNullOrEmpty(tree[14])) yield return new Placement(tree[14], id, "W", 100, firstDay+2);
            }
        }
        public int version;
        public string owner;
        public bool preseason, juniorPlayer;
        public Athlete[] roster;
        public HomeOpen[] domesticOpens;
        public NationalDraw[] domesticNationals;
        public string[] earnedLicences;
        [NonSerialized] Dictionary<string,Athlete> byId;
        [NonSerialized] HashSet<string> earned;
        static void Require(bool ok) { if (!ok) throw new ArgumentException("Dunia atau hasil pramusim slot tidak valid."); }
        static string Number(int n) => n.ToString(CultureInfo.InvariantCulture);
        static int Pick(ref uint state,int count) => (int)(NationalDraw.Random(ref state) % (uint)count);
        static void Shuffle<T>(T[] a, ref uint rng)
        { for (int i = a.Length-1; i>0; i--) { int j = Pick(ref rng,i+1); (a[i],a[j]) = (a[j],a[i]); } }
        internal static CareerWorld Create(string slotId, string playerId, bool preseason) => CreateForOrigin(slotId, playerId, preseason, false);
        internal static CareerWorld CreateForOrigin(string slotId, string playerId, bool simulate, bool junior)
        {
            Require(Guid.TryParseExact(slotId,"N",out _) && playerId != null && playerId.StartsWith(slotId+":athlete:",StringComparison.Ordinal));
            var w = new CareerWorld { version=Version, owner=slotId, juniorPlayer=junior, preseason=simulate, roster=new Athlete[800], domesticOpens=Array.Empty<HomeOpen>(), domesticNationals=Array.Empty<NationalDraw>(), earnedLicences=Array.Empty<string>() };
            uint rng = unchecked((uint)CareerCalendar.Seed(slotId + "/roster/v1"));
            int[] total = {junior ? 95:96,junior ? 257:256,240,144,63}, home = {junior ? 7:8,junior ? 16:15,13,8,3};
            var pools = Nations.Select(n => new List<int>()).ToArray(); int nation=1;
            for (int g=0;g<total.Length;g++)
            {
                pools[0].AddRange(Enumerable.Repeat(g,home[g]));
                for (int i=home[g]; i<total[g]; i++) { pools[nation].Add(g); nation = nation % 47 + 1; }
            }
            string prefix = slotId + ":athlete:";
            Require(int.TryParse(playerId.Substring(prefix.Length), NumberStyles.None, CultureInfo.InvariantCulture, out int player)
                && (uint)player < Career.Athletes.Length && playerId == prefix + Number(player));
            w.roster[0] = new Athlete { id=playerId,name=Career.Athletes[player],noc=Nations[0],group=junior?0:1,birthYear=2027-18,stats=Enumerable.Repeat(70,11).ToArray() };
            int n=1;
            for (int country=0;country<Nations.Length;country++)
            {
                var groups = pools[country].ToArray(); Shuffle(groups,ref rng);
                for (int i=0;i<groups.Length;i++,n++)
                {
                    int g=groups[i], style=Pick(ref rng,5); string noc=Nations[country];
                    string id = country==0 && i<OpeningIds.Length ? OpeningIds[i] : noc.ToLowerInvariant()+"-"+Number(i+1);
                    string name = country==0 && i<OpeningIds.Length ? LocalOpen.NameOf(id) : First[(n-1)%First.Length]+" "+Last[(n-1)/First.Length];
                    var stats=new int[11]; for (int k=0;k<11;k++) stats[k]=Math.Min(Caps[style,k], Low[g]+Pick(ref rng, High[g]-Low[g]+1));
                    w.roster[n]=new Athlete { id=id,name=name,noc=noc,group=g,style=style,stats=stats,birthYear=2027-(g==0 ? 13+Pick(ref rng,6) : 19+Pick(ref rng,17)) };
                }
            }
            if (simulate) w.PlayOpeningSeason(); return w;
        }
        Dictionary<string,Athlete> Index => byId ??= roster.ToDictionary(a => a.id,StringComparer.Ordinal);
        internal IEnumerable<string> DomesticNpcIds => roster.Skip(1).Take(47).Select(a=>a.id);
        internal bool IsHomeNpc(string id) => id != null && Index.TryGetValue(id,out var a) && a != roster[0] && a.noc == Nations[0];
        internal bool HasNationalLicence(string id) => IsHomeNpc(id) && (Index[id].group>=2 || (earned ??= new HashSet<string>(earnedLicences,StringComparer.Ordinal)).Contains(id));
        internal double Strength(string id) => Index[id].Strength;
        internal string NameOf(string id) => Index[id].name;
        static int Start(int block) => -364+28*block;
        Edition National(int block)
        {
            string id = "preseason-IDN-national-"+Number(block+1); int start=Start(block)+7;
            return new Edition {id=id, kind=CareerCalendar.NationalKind, rules="Official15",rulesetVersion=1, seed=CareerCalendar.Seed(owner+id),startDay=start,entryCloseDay=start-2,endDay=start+4};
        }
        void PlayOpeningSeason()
        {
            var opens=new List<HomeOpen>(); var nationals=new List<NationalDraw>(); var results=new List<Placement>();
            var licences=new HashSet<string>(DomesticNpcIds.Where(id => Index[id].group>=2),StringComparer.Ordinal);
            var waiting=new Dictionary<string,int>(StringComparer.Ordinal);
            var home=DomesticNpcIds.Where(id=>Index[id].group>0).ToArray();
            for (int block=0;block<13;block++)
            {
                int start=Start(block); var e=National(block); int open=e.startDay-14;
                var entrants=licences.OrderBy(id=>id,StringComparer.Ordinal).ToArray();
                var ranks=LocalStanding.RankResults(results.Where(p=>p.resultDay<start && p.resultDay>start-364),NameOf).ToDictionary(row=>row.athleteId);
                var requests=entrants.Select(id=>{ ranks.TryGetValue(id,out var row); return new NationalDraw.Applicant {athleteId=id,rank=row?.rank??-1,points=row?.points??0,requestedDay=open,waitingSinceDay=waiting.TryGetValue(id,out int since)?since:open}; }).ToArray();
                uint rng=unchecked((uint)CareerCalendar.Seed(owner+"/preseason/local/"+Number(block))); Shuffle(home,ref rng);
                for (int i=0;i<home.Length;i+=8)
                {
                    var slots=new string[8]; Array.Copy(home,i,slots,0,Math.Min(8,home.Length-i));
                    var meet=HomeOpen.Play(this,"preseason-IDN-local-"+Number(block+1)+"-"+Number(i/8+1),start,slots);
                    var placements=meet.Results(false).ToArray(); opens.Add(meet); results.AddRange(placements);
                    foreach(var p in placements) if (p.finalPlacement=="W" || p.finalPlacement=="F") licences.Add(p.athleteId);
                }
                var draw=NationalDraw.Lock(e,start,requests);
                for (int day=e.startDay;day<=e.endDay;day++) draw.ResolveNpcDay(day,roster[0].id,Strength);
                foreach(var a in draw.applicants) { if (a.status==NationalDraw.Rejected) waiting[a.athleteId]=a.waitingSinceDay; else waiting.Remove(a.athleteId); }
                nationals.Add(draw); results.AddRange(draw.PublishedPlacements(e.endDay+1));
                foreach(var row in LocalStanding.RankResults(results,NameOf).Take(16)) licences.Add(row.athleteId);
            }
            domesticOpens=opens.ToArray(); domesticNationals=nationals.ToArray(); earnedLicences=licences.Where(id=>Index[id].group<2).OrderBy(id=>id,StringComparer.Ordinal).ToArray();
        }
        internal IEnumerable<Placement> PreseasonPlacements(int publicationDay)
        {
            if (!preseason || publicationDay>=364) yield break;
            foreach(var meet in domesticOpens) if (meet.firstDay+2<publicationDay && meet.firstDay+2>publicationDay-364)
                foreach(var p in meet.Results(false)) if(p.resultDay>publicationDay-364) yield return p;
            foreach(var d in domesticNationals) foreach(var p in d.PublishedPlacements(publicationDay)) yield return p;
        }
        internal void Validate(string slotId, string playerId)
        {
            Require(version==Version && owner==slotId && roster?.Length==800 && roster[0]!=null && roster[0].id==playerId && domesticOpens!=null && domesticNationals!=null && earnedLicences!=null);
            var ids=new HashSet<string>(StringComparer.Ordinal); int[] groups=new int[5];
            for (int i=0;i<roster.Length;i++)
            {
                var a=roster[i]; int country=i<48?0:1+(i-48)/16;
                Require(a!=null && !string.IsNullOrWhiteSpace(a.id) && ids.Add(a.id) && !string.IsNullOrWhiteSpace(a.name) && a.noc==Nations[country] && (uint)a.group<5 && (uint)a.style<5 && a.stats?.Length==11);
                if (i>0) { groups[a.group]++; Require(a.birthYear>=2027-(a.group==0?18:35) && a.birthYear<=2027-(a.group==0?13:19)); }
                for(int k=0;k<11;k++) Require(a.stats[k]>=1 && a.stats[k]<=Caps[a.style,k]);
            }
            Require(groups.SequenceEqual(new[]{juniorPlayer?95:96,juniorPlayer?257:256,240,144,63}) && OpeningIds.SequenceEqual(roster.Skip(1).Take(7).Select(a=>a.id)));
            byId=null; earned=null;
            Require(earnedLicences.All(IsHomeNpc) && earnedLicences.Distinct().Count()==earnedLicences.Length);
            if(!preseason) { Require(domesticOpens.Length==0 && domesticNationals.Length==0 && earnedLicences.Length==0); return; }
            int flights=(roster.Skip(1).Take(47).Count(a=>a.group>0)+7)/8;
            Require(domesticOpens.Length==13*flights && domesticNationals.Length==13);
            var licenceProof=new HashSet<string>(StringComparer.Ordinal); var placements=new List<Placement>();
            for (int block=0;block<13;block++)
            {
                var entered=new HashSet<string>(StringComparer.Ordinal);
                for (int flight=0;flight<flights;flight++)
                {
                    var o=domesticOpens[block*flights+flight]; Require(o!=null && o.firstDay==Start(block) && o.id=="preseason-IDN-local-"+Number(block+1)+"-"+Number(flight+1) && o.field?.Length==8);
                    foreach(string id in o.field) if(!string.IsNullOrEmpty(id)) Require(IsHomeNpc(id) && Index[id].group>0 && entered.Add(id));
                    foreach(var p in o.Results(true)) { placements.Add(p); if (p.finalPlacement=="F"||p.finalPlacement=="W") licenceProof.Add(p.athleteId); }
                }
                Require(entered.Count==roster.Skip(1).Take(47).Count(a=>a.group>0));
                var d=domesticNationals[block]; var e=National(block); Require(d!=null && d.applicants!=null && d.applicants.All(a=>a!=null && IsHomeNpc(a.athleteId)));
                d.Validate(new Career {v2Id=slotId,day=e.endDay},e,new Dictionary<string,Career.Result>(),NameOf);
                placements.AddRange(d.PublishedPlacements(e.endDay+1));
                foreach(var row in LocalStanding.RankResults(placements,NameOf).Take(16)) licenceProof.Add(row.athleteId);
            }
            Require(licenceProof.Where(id=>Index[id].group<2).ToHashSet().SetEquals(earnedLicences));
        }
    }
}
