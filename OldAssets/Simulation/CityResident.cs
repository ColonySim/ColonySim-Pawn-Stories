using System;

namespace PawnStories
{
    // Где наследование, реализация, или хоть какая то привязка к Pawn, SimObject?
    public sealed class CityResident
    {
        sealed class Skill
        {
            // Немного настораживает, что мы подвязываем все возможные характеристики к одному типу данных.
            // При последующих реализациях модуля, мы можем пойти в опримизацию, и облегчать хранимые данные через типы данных.
            // Скилл, даже в рамках этой хреновой реализации с привязкой к модели города плохая идея, ибо мы уже используем это в словаре терминов.
            // Тут же хранятся и черты личности к примеру
            // Вложенность в сити резидент отключает доступ к нему извне. Я уж молчу, что сам сити резидент слишком привязан к модели.
            public double value, original, lastChange;
            public int practiced;
        }

        readonly Skill[] known;
        readonly CityDesign design;
        readonly int seed;
        public int Id { get; }
        public readonly byte[] Groups = new byte[8];
        public int Knowledge { get; internal set; }
        public double Wallet { get; internal set; }
        internal bool Delayed, Hungry;
        public string Activity { get; internal set; } = "Начало наблюдения";
        public int Wake { get; }
        public string Name { get; }

        internal CityResident(int id, CityDesign design, Random random)
        {
            Id = id;
            this.design = design;
            known = new Skill[design.skills.Length];
            seed = unchecked(design.seed * 397 ^ id * 486187739);
            for (int a = 0; a < Groups.Length; a++)
            {
                var rules = design.axes[a].groups;
                int sum = 0;
                foreach (var g in rules) sum += g.weight;
                int pick = random.Next(sum), n = 0;
                while (pick >= rules[n].weight) pick -= rules[n++].weight;
                Groups[a] = (byte)n;
            }
            Wake = (4 + Groups[5] * 4 + random.Next(3)) % 24;
            Wallet = 2 + Groups[3] * 14 + random.Next(10);
            Knowledge = 1 << (Groups[0] == 3 ? 1 : 0);
            if (Groups[6] == 0 || Groups[2] >= 3) Knowledge |= 2;
            if (Groups[6] == 4) Knowledge |= 4;
            string[] first = { "Саша","Женя","Слава","Валя","Миша","Лена","Рита","Дима","Оля","Антон","Вера","Марк" };
            Name = first[random.Next(first.Length)] + " · " + (id + 1);
        }

        public bool In(int axis, int group) => Groups[axis] == group;
        public double Mean(int skill)
        {
            double result = design.skills[skill].mean;
            for (int i = 0; i < Groups.Length; i++)
            {
                var rule = design.axes[i].groups[Groups[i]];
                result += skill == 0 ? rule.repair : skill == 1 ? rule.logistics : skill == 2 ? rule.science : skill == 3 ? rule.sociability : rule.persistence;
            }
            return result;
        }

        static double Gaussian(int key)
        {
            var r = new Random(key);
            return Math.Sqrt(-2 * Math.Log(1-r.NextDouble())) * Math.Cos(2 * Math.PI * r.NextDouble());
        }

        public bool Read(int i, out double value, out double original, out double lastChange)
        {
            var s = known[i];
            value = s?.value ?? 0; original = s?.original ?? 0; lastChange = s?.lastChange ?? 0;
            return s != null;
        }

        public double Request(int i, int turn)
        {
            if (known[i] == null)
            {
                // Shared aptitude gives the three Gaussian residuals pairwise correlation 0.25.
                double z = .5 * Gaussian(seed) + Math.Sqrt(.75) * Gaussian(unchecked(seed + (i+1)*104729));
                double v = Math.Clamp(Mean(i) + z * design.skills[i].deviation, 0, 10);
                int idle = design.skills[i].kind == ParameterKind.Skill ? Math.Max(0, turn - design.retentionHours) : 0;
                double keep = Math.Pow(1 - design.forgettingRate, idle);
                known[i] = new Skill { original = v, value = v * (.7 + .3 * keep), practiced = 0 };
            }
            return known[i].value;
        }

        public double Estimate(int i) => known[i]?.value ?? Math.Clamp(Mean(i),0,10);

        public double TrainingTarget(int i) => Math.Min(9.95, 7 + .28 * Mean(i) + ((Knowledge & 8) != 0 ? .45 : 0));

        internal void AdvanceSkills(int turn, int practice)
        {
            if (practice >= 0) Request(practice, turn - 1);
            for (int i = 0; i < known.Length; i++)
            {
                var s = known[i];
                if (s == null || design.skills[i].kind != ParameterKind.Skill) continue;
                double before = s.value;
                if (i == practice)
                {
                    double target = TrainingTarget(i);
                    s.value += Math.Max(0, target - before) * design.trainingRate * (.7 + .06 * Estimate(4));
                    s.practiced = turn;
                }
                else if (turn - s.practiced > design.retentionHours)
                    s.value -= Math.Max(0, before - s.original * .70) * design.forgettingRate;
                s.lastChange = s.value - before;

            }
        }
    }
}
