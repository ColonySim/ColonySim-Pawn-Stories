using System;
using UnityEngine;

namespace PawnStories
{
    public sealed class ShiftPanel
    {
        const string Skill = "handling";
        readonly PawnStoriesRoot root;
        SceneServices bound;
        int orderSize;
        SharedScene world;
        GroupProfile group;
        SimulationActor shop, worker;
        JobOrder order;
        ActivityDefinition unloading, sorting;
        bool individual;
        string error;

        public ShiftPanel(PawnStoriesRoot root) => this.root = root;

        void Reset()
        {
            try
            {
                bound = root.Current;
                group = bound.Get<GroupProfile>();
                world = bound.Get<SharedScene>();
                var actors = bound.Get<ShiftActors>();
                error = null;
                order = null;
                if (actors == null || world == null) return;
                var skill = ShiftProfile.HandlingSkill();
                var catalog = new SimulationCatalog();
                catalog.AddParameter(skill);
                var rules = new ActivityRules(true, ActivityHours.Any, 1, 1, 1, Skill,
                    Array.Empty<ParameterTerm>(), Array.Empty<ParameterTerm>());
                unloading = catalog.SaveActivity("unload", "Разгрузка", rules, true);
                sorting = catalog.SaveActivity("sort", "Сортировка", new ActivityRules(true, ActivityHours.Any,
                    1, 0, 1, Skill, new[] { new ParameterTerm(Skill, 0.5f) }, Array.Empty<ParameterTerm>()), true);
                shop = actors.Shop;
                worker = actors.Worker;
                orderSize = actors.OrderSize;
                individual = group == null;
                Publish();
                error = null;
            }
            catch (ArgumentException ex) { error = ex.Message; }
        }

        void Publish()
        {
            order = shop.Issue(unloading, orderSize, 1);
            world.Publish(order);
            shop.Assign(order);
            if (individual) OfferToWorker();
        }

        void OfferToWorker()
        {
            var authority = world.Dispatch.Assignment.Active is HighestPriorityAssignment ? shop : worker;
            world.Offer(authority, worker, order, DailyPhase.Work);
        }

        public void Draw()
        {
            if (!root || !root.isActiveAndEnabled) { GUILayout.Label("Для смены нужен активный Simulation Root."); return; }
            if (GUILayout.Button("Начать заново с модулями из Inspector")) root.Rebuild();
            if (root.ConfigurationError != null) { GUILayout.Label(root.ConfigurationError); return; }
            if (root.Current == null) return;
            if (bound != root.Current) Reset();
            if (error != null) { GUILayout.Label(error); return; }
            if (group != null) GUILayout.Label($"В смене {group.Count}     В фоновом расчёте {group.Members.AggregateWorkerCount}");
            if (world == null) { GUILayout.Label("Для обработки тиков подключите Shared World."); return; }
            GUILayout.Label($"Тик {world.Tick}");
            if (order == null)
            {
                GUILayout.Label("Для рабочих поручений подключите Pawn Behavior.");
                if (GUILayout.Button("Выполнить один тик")) world.Step();
                return;
            }
            GUILayout.Label($"Ордер «Разгрузка»     Осталось {order.Remaining} из {order.Total}");
            if (!individual && GUILayout.Button("Передать часть работы отдельной пешке"))
            {
                group.RevealMember(worker.Id);
                group.Members.SetIndividualExecution(worker.Id, true);
                individual = true;
                worker.Assign(worker.Issue(sorting, 8, 0));
                if (order.Remaining > 0) OfferToWorker();
            }
            if (individual)
            {
                bool known = worker.Parameters.TryRead(Skill, out float skill);
                GUILayout.Label(known ? $"Навык работника: {skill:F2}" : "Навык ещё не раскрыт");
                GUILayout.Label($"Занятие: {worker.Current?.Order.Activity.Name ?? "свободен"}");
                bool central = world.Dispatch.Assignment.Active is HighestPriorityAssignment;
                if (GUILayout.Button(central ? "Вернуть самостоятельный выбор" : "Включить назначение по приоритету"))
                {
                    if (central) world.Dispatch.Assignment.Remove("priority");
                    else world.Dispatch.Assignment.Install("priority", new HighestPriorityAssignment());
                    if (order.Remaining > 0) OfferToWorker();
                }
            }
            if (order.Remaining == 0 && GUILayout.Button("Опубликовать следующий ордер")) Publish();
            if (GUILayout.Button("Выполнить один тик")) world.Step();
        }
    }
}
