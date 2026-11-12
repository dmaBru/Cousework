using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class GameEventChoice
{
    public string buttonText;
    public System.Action onChosen;
}

public class GameEvent
{
    public string title;
    public string description;
    public string effectText;
    public List<GameEventChoice> choices = new List<GameEventChoice>();
}

public class EventManager : MonoBehaviour
{
    public static EventManager Instance { get; private set; }

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
    }

    public void TriggerRandomEvent(MapNode node)
    {
        if (EventDialogUI.Instance == null)
        {
            GameObject uiObj = new GameObject("EventDialogUI");
            uiObj.AddComponent<EventDialogUI>();
        }
        // Случайно выбираем одно из 3 событий (0, 1 или 2)
        int roll = Random.Range(0, 3);
        GameEvent ev = null;

        switch (roll)
        {
            case 0:
                ev = CreateEvent1_LossOfUnit();
                break;
            case 1:
                ev = CreateEvent2_GainRandomUnit();
                break;
            case 2:
                ev = CreateEvent3_ChoiceOfTwoUnits();
                break;
        }

        EventDialogUI.Instance.Show(ev, () =>
        {
            // По завершении выбора: помечаем узел как пройденный и обновляем карту
            RunManager.CurrentNode = node;
            RunManager.CompleteCurrentNode();
            if (GlobalMapView.Instance != null)
            {
                GlobalMapView.Instance.RefreshNodeVisuals();
            }
            if (SquadManager.Instance != null)
            {
                SquadManager.Instance.RefreshSquadUI();
            }
        });
    }

    #region Событие 1: Потеря одного из юнитов

    private GameEvent CreateEvent1_LossOfUnit()
    {
        var ev = new GameEvent();
        ev.title = "Обвал в древнем склепе";
        if (SquadManager.ArmyRoster.Count > 0)
        {
            int randomIndex = Random.Range(0, SquadManager.ArmyRoster.Count);
            SquadUnit victim = SquadManager.ArmyRoster[randomIndex];
            string victimName = victim.blueprint != null ? victim.blueprint.unitName : "слуга";
            ev.description = "Обыскивая полуразрушенный склеп в поисках древних костей, ваш отряд попадает под внезапный каменный обвал. Тяжёлые плиты погребают под собой одного из ваших воинов.";
            ev.effectText = $"Эффект: Уничтожен ваш слуга: <b>{victimName}</b>.";
            ev.choices.Add(new GameEventChoice
            {
                buttonText = "«Кости легко заменить. Идём дальше.»",
                onChosen = () =>
                {
                    SquadManager.ArmyRoster.RemoveAt(randomIndex);
                    Debug.Log($"[Event] Юнит {victimName} уничтожен в событии.");
                }
            });
        }
        else
        {
            ev.description = "Обыскивая полуразрушенный склеп, вы попадаете под внезапный каменный обвал. К счастью, ваш отряд пуст — оползень потревожил лишь вековую пыль.";
            ev.effectText = "Эффект: Терять некого — ваш отряд пуст.";
            ev.choices.Add(new GameEventChoice
            {
                buttonText = "«Мне нечего терять. Идём дальше.»",
                onChosen = () => { }
            });
        }
        return ev;
    }

    #endregion

    #region Событие 2: Получение случайного юнита

    private GameEvent CreateEvent2_GainRandomUnit()
    {
        var ev = new GameEvent();
        ev.title = "Бесхозные останки";
        ev.description = "В густом придорожном тумане вы натыкаетесь на заброшенное захоронение воина. Вложив часть тёмной магии в полуистлевшие кости, вы заставляете мертвеца подняться и присягнуть вам на верность.";
        UnitBlueprint randomBp = GetRandomUndeadBlueprint();
        string unitName = randomBp != null ? randomBp.unitName : "Мертвец";
        ev.effectText = $"Эффект: К вашему войску присоединяется <b>{unitName}</b>.";
        ev.choices.Add(new GameEventChoice
        {
            buttonText = "«Восстань и служи своему новому господину!»",
            onChosen = () =>
            {
                if (randomBp != null)
                {
                    SquadManager.ArmyRoster.Add(new SquadUnit(randomBp, isSelected: false));
                    Debug.Log($"[Event] В отряд добавлен {unitName}.");
                }
            }
        });
        return ev;
    }

    #endregion

    #region Событие 3: Выбор одного из двух юнитов

    private GameEvent CreateEvent3_ChoiceOfTwoUnits()
    {
        var ev = new GameEvent();
        ev.title = "Выбор жнеца";
        ev.description = "На старом пепелище лежат останки двух павших воинов разных ремёсел. Ваши тёмные силы ограничены — энергии ритуала хватит, чтобы воскресить только одного из них.";
        ev.effectText = "Эффект: Выберите одного бойца, чьи кости вы поднимете.";
        UnitBlueprint bp1, bp2;
        GetTwoDistinctBlueprints(out bp1, out bp2);
        string name1 = bp1 != null ? bp1.unitName : "Боец 1";
        string name2 = bp2 != null ? bp2.unitName : "Боец 2";
        // Кнопка выбора 1
        ev.choices.Add(new GameEventChoice
        {
            buttonText = $"Поднять {name1}  —  «Твои навыки пригодятся!»",
            onChosen = () =>
            {
                if (bp1 != null)
                {
                    SquadManager.ArmyRoster.Add(new SquadUnit(bp1, isSelected: false));
                    Debug.Log($"[Event] Игрок выбрал: {name1}.");
                }
            }
        });
        // Кнопка выбора 2
        ev.choices.Add(new GameEventChoice
        {
            buttonText = $"Поднять {name2}  —  «Встань!»",
            onChosen = () =>
            {
                if (bp2 != null)
                {
                    SquadManager.ArmyRoster.Add(new SquadUnit(bp2, isSelected: false));
                    Debug.Log($"[Event] Игрок выбрал: {name2}.");
                }
            }
        });
        return ev;
    }

    #endregion

    #region Хелперы пула нежити

    private List<UnitBlueprint> GetAvailablePool()
    {
        if (SquadManager.Instance != null && SquadManager.Instance.defaultStartingUnits.Count > 0)
        {
            return SquadManager.Instance.defaultStartingUnits;
        }
        return new List<UnitBlueprint>();
    }
    private UnitBlueprint GetRandomUndeadBlueprint()
    {
        var pool = GetAvailablePool();
        if (pool.Count == 0) return null;
        return pool[Random.Range(0, pool.Count)];
    }
    private void GetTwoDistinctBlueprints(out UnitBlueprint first, out UnitBlueprint second)
    {
        var pool = GetAvailablePool();
        if (pool.Count >= 2)
        {
            int idx1 = Random.Range(0, pool.Count);
            int idx2 = Random.Range(0, pool.Count);
            while (idx2 == idx1)
            {
                idx2 = Random.Range(0, pool.Count);
            }
            first = pool[idx1];
            second = pool[idx2];
        }
        else if (pool.Count == 1)
        {
            first = pool[0];
            second = pool[0];
        }
        else
        {
            first = null;
            second = null;
        }
    }

    #endregion
}
