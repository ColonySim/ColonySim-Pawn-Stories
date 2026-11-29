using System;
using System.Collections.Generic;

namespace PawnStories
{
    [Serializable]
    public sealed class CityGroupRule
    {
        public string name;
        public int weight = 1;
        public float repair, logistics, science, sociability, persistence;
    }

    [Serializable]
    public sealed class CityAxis
    {
        public string name;
        public CityGroupRule[] groups;
    }

    [Serializable]
    public sealed class CityMeasure
    {
        public string name;
        public float mean, deviation;
        public ParameterKind kind;
    }

    [Serializable]
    public sealed class CityDesign
    {
        public int population = 1000, seed = 4271, transitSeats = 180;
        public float foodPerPerson = 8, energyPerPerson = 12;
        public CityAxis[] axes;
        public CityMeasure[] skills;
        public float trainingRate = .003f, forgettingRate = .0004f;
        public int retentionHours = 72;

        public static CityDesign Example()
        {
            CityAxis Axis(string title, string[] names, int[] weights, float[] repair, float[] logistics, float[] science)
            {
                var rules = new CityGroupRule[names.Length];
                for (int i = 0; i < rules.Length; i++)
                    rules[i] = new CityGroupRule { name = names[i], weight = weights[i], repair = repair[i], logistics = logistics[i], science = science[i] };
                if (title == "Сообщество")
                    for (int i = 0; i < rules.Length; i++)
                    {
                        rules[i].sociability = new[] { .1f, 1.5f, .8f, -.6f, .3f }[i];
                        rules[i].persistence = new[] { .7f, .1f, 1f, .5f, .3f }[i];
                    }
                return new CityAxis { name = title, groups = rules };
            }
            var zero = new float[5];
            return new CityDesign {
                skills = new[] { Measure("Ремонт", 3.4f, 1.15f), Measure("Логистика", 4, 1.2f), Measure("Исследование", 3, 1.05f), Measure("Общительность", 4.8f, 1.4f, ParameterKind.Trait), Measure("Упорство", 5, 1.3f, ParameterKind.Trait) },
                axes = new[] {
                    Axis("Организация", new[]{"Пищевой комбинат","Энергосеть","Перевозчик","Институт","Мастерские"},new[]{29,17,16,14,24},new[]{0f,1,0,0,2},new[]{1f,0,2,0,0},new[]{0f,0,0,2,0}),
                    Axis("Поколение",new[]{"Младшие взрослые","Молодые взрослые","Среднее поколение","Старшие взрослые","Старейшины"},new[]{14,25,32,21,8},new[]{-.4f,0,.3f,.5f,.6f},zero,zero),
                    Axis("Образование",new[]{"Самообразование","Общая школа","Училище","Университет","Аспирантура"},new[]{11,30,27,25,7},new[]{0f,0,.8f,0,0},zero,new[]{-.2f,0,.1f,.9f,1.6f}),
                    Axis("Средства",new[]{"Живут в долг","Без накоплений","С малым резервом","С накоплениями","Инвесторы"},new[]{8,23,39,24,6},zero,zero,zero),
                    Axis("Дорога на работу",new[]{"Пешеходы","Велосипедисты","Автобусные пассажиры","Ездят вместе","Работают рядом с домом"},new[]{18,16,38,18,10},zero,zero,zero),
                    Axis("Режим дня",new[]{"Ранняя смена","Утренняя смена","Дневная смена","Вечерняя смена","Ночная смена"},new[]{17,38,24,14,7},zero,zero,zero),
                    Axis("Сообщество",new[]{"Клуб изобретателей","Соседский совет","Спортклуб","Городской архив","Садовое товарищество"},new[]{16,22,24,12,26},new[]{.5f,0,0,0,0},zero,new[]{.4f,0,0,.6f,0}),
                    Axis("Домохозяйство",new[]{"Живут одни","Пары","Семьи с детьми","Несколько поколений","Совместная аренда"},new[]{17,22,31,14,16},zero,zero,zero)
                }
            };
        }

        static CityMeasure Measure(string name,float mean,float deviation, ParameterKind kind = ParameterKind.Skill) => new CityMeasure { name = name, mean = mean, deviation = deviation, kind=kind };

        public void Validate()
        {
            if (population < 1 || population > 100000 || transitSeats < 1 || axes?.Length != 8 || skills?.Length != 5 ||
                !(foodPerPerson >= 0 && energyPerPerson >= 0 && trainingRate >= 0 && trainingRate <= 1 &&
                  forgettingRate >= 0 && forgettingRate <= 1) || retentionHours < 0)
                throw new ArgumentException("Проверьте численность, запасы, транспорт и темпы обучения.");
            foreach (var skill in skills)
                if (skill == null || !(skill.deviation > 0) || !ParameterDistribution.Finite(skill.mean) ||
                    !ParameterDistribution.Finite(skill.deviation)) throw new ArgumentException("Для навыка нужны среднее и положительное σ.");
            foreach (var axis in axes)
            {
                if (axis?.groups?.Length != 5) throw new ArgumentException("В каждой из восьми категорий нужно пять групп.");
                int total = 0;
                foreach (var g in axis.groups)
                {
                    if (g == null || string.IsNullOrWhiteSpace(g.name) || g.weight < 0 ||
                        !ParameterDistribution.Finite(g.repair) || !ParameterDistribution.Finite(g.logistics) || !ParameterDistribution.Finite(g.science))
                        throw new ArgumentException("Проверьте веса и поправки групп.");
                    total = checked(total + g.weight);
                }
                if (total == 0) throw new ArgumentException("Сумма весов группы должна быть положительной.");
            }
        }
    }
}
