using System;
using System.Collections.Generic;
// Я начал с этого файла. Может будет не очень последовательно, но буду помечать, и писать, что как по моему не так. Уже с порога вижу, что реализация слишком зафиксировалась
// на реализации конкретной модели, хотя вся суть проекта в том, что можно менять и модель, и симулируемые модули, как перчатки, не говоря уже о контексте конкретной симуляции
// Из за чего напрашивается потребность в большей абстракции, регулярных выражениях, и ООП паттернов, которые я сомневаюсь, что были применены на достаточном уровне
// Код нагенерен Астрой, в ревью помогал бесплатный чат с глубоким обдумыванием. Вроде это луна, но могу ошибаться.
namespace PawnStories
{
    public sealed class CityHour
    {
        // Сбор и хранение статистики необходимо отделить от логики симуляции.
        // Для событийных метрик целесообразно использовать Observer,
        // для метрик состояния — снятие Snapshot по завершении шага симуляции.
        // Сам CityHour допустим как DTO, однако жёстко заданный набор полей
        // ограничивает расширяемость и привязывает статистику к конкретной модели.
        // Вместо этого стоит использовать коллекцию метрик с уникальными
        // идентификаторами и регистрируемыми стратегиями их вычисления (Strategy).
        // Связанные метрики желательно вычислять за один проход по сущностям.
        public int seats;
        public double spoiled;
        public int turn, working, sleeping, riding, waiting, trips, eating;
        public double madeFood, usedFood, madeEnergy, usedEnergy, turnover, food, energy, research;
        public readonly int[] jobs = new int[5];
    }

    public sealed class CitySimulation
    {
        // God Object с перегрузом ответственности и жёсткой привязкой
        // к конкретной модели города. Слабая интеграция с архитектурой
        // модулей и модов.

        // Система мемов должна быть вынесена в самостоятельный модуль
        // или зависимый мод, в зависимости от возможности автономной симуляции.
        // Определения мемов и граф зависимостей между ними должны
        // загружаться из конфигурации.
        // Битовые маски допустимы как внутренняя оптимизация реализации,
        // но не должны определять внешний контракт системы знаний.

        // Работы представляют отдельную предметную область.
        // Необходимо отделить определения работ, требования к исполнителям
        // и логику выполнения. Конкретный набор работ и их параметры
        // должны задаваться конфигурацией соответствующего модуля или мода.
        public static readonly string[] Memes = { "Учет запасов", "Измерение нагрузки", "Хранение зерна", "Балансировка сети", "Холодовая цепь", "Умный склад" };
        public static readonly int[] Requires = { 0, 0, 1, 2, 5, 24 };
        public static readonly string[] Jobs = { "Выпуск продуктов", "Генерация энергии", "Доставка грузов", "Исследование", "Обслуживание техники" };
        static readonly int[] JobSkills = { 1, 0, 1, 2, 0 };
        public CityDesign Design { get; }
        // Ядро симуляции должно оперировать SimObjects а не пешками.
        public CityResident[] Residents { get; }
        public CityCompany[] Companies { get; } = new CityCompany[5];
        public CityHour Last { get; private set; }
        public readonly List<CityHour> History = new();
        public double Treasury { get; private set; }
        public int Project { get; private set; } = 2;
        public double Research { get; private set; }
        public int Turn => Last.turn;
        public int Hour => (8 + Turn) % 24;
        readonly Random random;
        readonly int[,] contacts = new int[5,6], colleagues = new int[5,6];
        double maintained = 1;
        double food, energy;

        public CitySimulation(CityDesign design)
        { 
            design.Validate();
            Design = design;
            random = new Random(design.seed);
            Residents = new CityResident[design.population];
            string[] services = { "Проверка запасов", "Обслуживание сети", "Осмотр транспорта", "Передача знаний", "Осмотр техники" };
            for (int i = 0; i < Companies.Length; i++) Companies[i] = new CityCompany(i, Jobs[i], services[i]);
            for (int i = 0; i < Residents.Length; i++)
            {
                var p = Residents[i] = new CityResident(i, design, random);
                Companies[p.Groups[0]].Staff++;
                if ((p.Knowledge & 4) != 0) p.Knowledge |= 1;
                if (i < 16) for (int k = 0; k < design.skills.Length; k++) p.Request(k, 0);
            }
            food = design.foodPerPerson * Residents.Length;
            energy = design.energyPerPerson * Residents.Length;
            Treasury = 100 * (double)Residents.Length;
            Last = new CityHour { food = food, energy = energy };
            History.Add(Last);
        }

        public bool Matches(CityResident p, int axis, int group, int secondAxis, int secondGroup) =>
            (axis < 0 || p.In(axis,group)) && (secondAxis < 0 || p.In(secondAxis,secondGroup));

        public int Refine(int axis,int group,int secondAxis,int secondGroup,int skill,int limit)
        {
            int completed = 0;
            foreach (var p in Residents)
            {
                if (completed >= limit) break;
                if (!Matches(p,axis,group,secondAxis,secondGroup)) continue;
                bool changed = false;
                for (int k = 0; k < Design.skills.Length; k++)
                    if ((skill < 0 || skill == k) && !p.Read(k,out _,out _,out _))
                    { p.Request(k,Turn); changed = true; }
                if (changed) completed++;
            }
            return completed;
        }

        public void Step()
        {
            int hour = Hour;
            var h = new CityHour { turn = Turn + 1, seats = Math.Max(1,(int)(Design.transitSeats * maintained)) };
            double deliveries = 0, repairs = 0;
            double foodTarget = Residents.Length * 4d, energyTarget = Residents.Length * 6d;
            for (int i=0;i<Companies.Length;i++) Companies[i].PlanHour(i, foodTarget-food, energyTarget-energy, Project<Memes.Length);
            Array.Clear(contacts,0,contacts.Length);
            Array.Clear(colleagues,0,colleagues.Length);
            foreach (var p in Residents)
                for (int m = 0; m < Memes.Length; m++)
                    if ((p.Knowledge & (1<<m)) != 0) { contacts[p.Groups[6],m]++; colleagues[p.Groups[0],m]++; }
            for (int n = 0; n < Residents.Length; n++)
            {
                var p = Residents[(int)(((long)n + h.turn * 31L) % Residents.Length)];
                int phase = (hour - p.Wake + 24) % 24, org = p.Groups[0], skill = -1;
                bool sleeping = phase >= 16;
                double demand = sleeping ? .06 : .16;
                double supplied = Math.Min(energy,demand);
                energy -= supplied; h.usedEnergy += supplied;
                if (sleeping) { p.Activity = "Сон"; h.sleeping++; }
                else if ((phase == 1 || phase == 10) && p.Groups[4] != 4)
                {
                    if (p.Groups[4] == 2)
                    {
                        h.trips++;
                        if (h.riding < h.seats) { h.riding++; p.Activity = "В автобусе"; }
                        else { h.waiting++; p.Delayed = phase == 1; p.Activity = "Путь пешком · автобус заполнен"; }
                    }
                    else p.Activity = "Дорога";
                }
                else if (phase == 2 && p.Delayed) { p.Delayed = false; p.Activity = "Опоздание · путь пешком"; }
                else if (phase >= 2 && phase < 10)
                {
                    skill = JobSkills[org];
                    double v = p.Request(skill,Turn);
                    double output = (1 + v / 10) * (p.Hungry ? .75 : 1) * maintained * (supplied >= demand || org == 1 ? 1 : .4);
                    var company = Companies[org];
                    bool commissioned = company.TakeHour();
                    p.Activity = commissioned ? company.ShiftOrder.Activity.Name : company.Service;
                    h.working++; h.jobs[org]++;
                    if (!commissioned)
                    {
                        if (org == 3) Learn(p);
                    }
                    else if (org == 0)
                    {
                        double amount = output * (2.8 + ((p.Knowledge & 4) != 0 ? .6 : 0) + ((p.Knowledge & 16) != 0 ? .5 : 0));
                        food += amount; h.madeFood += amount;
                    }
                    else if (org == 1)
                    {
                        double amount = output * (2.4 + ((p.Knowledge & 8) != 0 ? .8 : 0));
                        energy += amount; h.madeEnergy += amount;
                    }
                    if (org == 2) deliveries += output * ((p.Knowledge & 32) != 0 ? 1.2 : 1);
                    if (org == 4) repairs += output;
                    if (org == 3 && Project < Memes.Length)
                    {
                        if ((p.Knowledge & Requires[Project]) == Requires[Project])
                        {
                            Research += output; h.research += output;
                            if (Research >= Target) { p.Knowledge |= 1<<Project; Research = 0; Project++; }
                        }
                        else Learn(p);
                    }
                    double pay = Math.Min(Treasury, output * .17);
                    Treasury -= pay; p.Wallet += pay; h.turnover += pay;
                }
                else if (phase == 0 || phase == 11)
                {
                    double bought = Math.Min(1,Math.Min(food,p.Wallet));
                    food -= bought; p.Wallet -= bought; Treasury += bought;
                    h.usedFood += bought; h.turnover += bought;
                    p.Activity = bought >= 1 ? "Приём пищи" : "Поиск продуктов";
                    p.Hungry = bought < 1;
                    if (bought >= 1) h.eating++;
                }
                else { p.Activity = "Личное время"; Learn(p); }
                p.AdvanceSkills(h.turn,skill);
            }
            maintained = Math.Clamp(maintained - .004 + repairs / Residents.Length * .03, .65, 1);
            // Undelivered perishables spoil during this hour.
            h.spoiled = Math.Min(food, Math.Max(0, h.madeFood - deliveries * 6) * .05);
            food -= h.spoiled;
            h.food = food; h.energy = energy;
            Last = h; History.Add(h);
            if (History.Count > 73) History.RemoveAt(0);
        }

        public double Target => Math.Max(30, Residents.Length * (.18 + Project * .08));

        void Learn(CityResident p)
        {
            int m = random.Next(Memes.Length);
            int carriers = contacts[p.Groups[6],m] + colleagues[p.Groups[0],m];
            if (carriers > 0 && (p.Knowledge & Requires[m]) == Requires[m] &&
                random.NextDouble() < Math.Min(.65, carriers * (2 + .6 * p.Estimate(3)) / Residents.Length))
                p.Knowledge |= 1 << m;
        }
    }
}
