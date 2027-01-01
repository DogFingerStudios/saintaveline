// AI: Build mission tasks from their definitions and assign the host.
using System;

public struct MissionConfig
{
    public CharacterEntity Host;
}

public class MissionFactory
{
    private static readonly Lazy<MissionFactory> _instance =
        new(() => new MissionFactory());

    public static MissionFactory Instance => _instance.Value;

    // objectiveSO - the scriptable object defining the objective
    // host - the character entity that will be undertaking the objective
    public Mission CreateMissionFromSO(MissionSO missionSO, MissionConfig config)
    {
        Mission objective = new(missionSO.Copy(), config);

        foreach (TaskSO taskSO in missionSO.Tasks)
        {
            Task task = taskSO switch
            {
                ArriveAtTaskSO arriveAtGoalSO
                    => new ArriveAtTask(arriveAtGoalSO.Copy()) { Host = config.Host },

                CollectItemGoalSO collectItemGoalSO
                    => new CollectItemGoal(collectItemGoalSO.Copy()) { Host = config.Host },

                TimedArriveAtTaskSO timedArriveAtTaskSO
                    => new TimedArriveAtTask(timedArriveAtTaskSO.Copy()) { Host = config.Host },

                _ => throw new Exception("Unknown GoalSO type.")
            };

            objective.Tasks.Add(task);
        }

        return objective;
    }
}
