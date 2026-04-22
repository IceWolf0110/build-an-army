using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

namespace Watermelon
{
    [StaticUnload]
    public class MovementManager : MonoBehaviour
    {
        [SerializeField] MovementModeDatabase database;
        [SerializeField] MonoBehaviour mapScroller;

        private InputHandler inputHandler;

        private static MovementMode currentMovementMode;
        private static PlayerBehavior player;

        private static List<OppositeMover> oppositeMovers = new List<OppositeMover>();

        private bool IsInitialised { get; set; }

        private void Awake()
        {
            if (!IsInitialised) Initialise();
        }

        private void Initialise()
        {
            IsInitialised = true;

            currentMovementMode = null;
            player = null;
            oppositeMovers = new List<OppositeMover>();
        }

        public void Init(MovementModeType movementModeType, RoadData roadData)
        {
            if (!IsInitialised) Initialise();

            UIGame gameUI = UIController.GetPage<UIGame>();
            inputHandler = gameUI.InputHandler;

            inputHandler.OnPointerDragged += OnPointerDragged;
            inputHandler.OnPointerUped += OnPointerUp;
            inputHandler.OnPointerDowned += OnPointerDragged;
            currentMovementMode = CreateMovementMode(movementModeType, roadData);

            ConfigureMapScroller(movementModeType);
        }

        private void ConfigureMapScroller(MovementModeType movementModeType)
        {
            if (mapScroller == null)
                return;

            if (movementModeType != MovementModeType.worldboss_classic || currentMovementMode == null || currentMovementMode.ModeData == null)
            {
                ConfigureMapScrollerComponent(0f, false);
                return;
            }

            float speed = currentMovementMode.ModeData.ObstaclesMovementSpeed;
            if (speed <= 0f)
                speed = currentMovementMode.ModeData.ForwardSpeed;

            ConfigureMapScrollerComponent(speed, true);
        }

        private void ConfigureMapScrollerComponent(float speed, bool running)
        {
            if (mapScroller == null)
                return;

            MethodInfo configureMethod = mapScroller.GetType().GetMethod("Configure", BindingFlags.Public | BindingFlags.Instance);
            if (configureMethod == null)
                return;

            configureMethod.Invoke(mapScroller, new object[] { speed, running });
        }

        private void OnPointerDragged(Vector2 delta)
        {
            if (currentMovementMode == null) return;
            currentMovementMode.ProcessPointerInput(delta);
        }
        
        private void OnPointerUp(Vector2 delta)
        {
            if (currentMovementMode == null) return;
            currentMovementMode.ProcessPointerInput(Vector2.zero);
        }

        public void SetPlayer(PlayerBehavior player)
        {
            if (!IsInitialised) Initialise();

            MovementManager.player = player;
            if (currentMovementMode != null) player.SetIsMovingForward(currentMovementMode.ModeData.ForwardMovementEnabled);
        }

        public static void RegisterOppositeMover(OppositeMover oppositeMover)
        {
            if (!oppositeMovers.Contains(oppositeMover))
            {
                oppositeMovers.Add(oppositeMover);

                if (currentMovementMode != null)
                    currentMovementMode.UpdateOppositeMover(oppositeMover);
            }
        }

        public static void RemoveOppositeMover(OppositeMover oppositeMover)
        {
            oppositeMovers.Remove(oppositeMover);
        }

        public void SetInitialPosition(float z)
        {
            currentMovementMode.SetPosition(Vector3.forward * z);
        }

        public void ResetMovement()
        {
            currentMovementMode?.Reset();
        }

        public static void StopMoving()
        {
            for(int i = 0; i < oppositeMovers.Count; i++)
            {
                OppositeMover oppositeMover = oppositeMovers[i];

                oppositeMover.SetMoveSpeed(false, 0);

                player.SetIsMovingForward(false);
            }
        }

        private void Update()
        {
            if (!GameController.IsGameplayActive || !GameController.IsBattleStarted) return;
            if (currentMovementMode == null || player == null) return;
            currentMovementMode.Update();
            NetworkingPeer.Instant.EmmitEvent("playerStatUpdate", JsonUtility.ToJson(currentMovementMode.Position));

            player.UpdatePosition(currentMovementMode.Position);
        }

        private void OnDestroy()
        {
            if (inputHandler != null)
            {
                inputHandler.OnPointerDragged -= OnPointerDragged;
            }

            if (mapScroller != null)
                ConfigureMapScrollerComponent(0f, false);

            currentMovementMode = null;

            oppositeMovers.Clear();
        }

        private MovementMode CreateMovementMode(MovementModeType modeType, RoadData roadData)
        {
            if (database == null)
            {
                Debug.LogError("MovementManager: MovementModeDatabase is not assigned.");
                return null;
            }

            MovementModeData data = database.GetModeData(modeType);
            if (data == null)
            {
                Debug.LogWarning($"MovementManager: ModeData for '{modeType}' is missing. Falling back to Classic.");
                data = database.GetModeData(MovementModeType.Classic);
                if (data == null)
                {
                    Debug.LogError("MovementManager: Classic ModeData is missing in database.");
                    return null;
                }
            }
            
            
            
            if (player != null) player.SetIsMovingForward(data.ForwardMovementEnabled);

            switch (modeType)
            {
                case MovementModeType.Classic:

                    ClassicMovementMode classicMode = new ClassicMovementMode(data);
                    classicMode.SetRoadWidth(roadData.RoadWidth);

                    return classicMode;

                case MovementModeType.Sideways:

                    SidewaysMovementMode sidewaysMode = new SidewaysMovementMode(data);
                    sidewaysMode.SetRoadWidth(roadData.RoadWidth);

                    return sidewaysMode;

                case MovementModeType.Freewalk:

                    FreewalkMovementMode freewalkMovementMode = new FreewalkMovementMode(data);
    
                    return freewalkMovementMode;

                case MovementModeType.worldboss_classic:

                    WorldBossClassicMovementMode worldBossClassicMode = new WorldBossClassicMovementMode(data);
                    worldBossClassicMode.SetRoadWidth(roadData.RoadWidth);

                    return worldBossClassicMode;
            }

            return null;
        }

        private static void UnloadStatic()
        {
            oppositeMovers = new List<OppositeMover>();

            player = null;
            currentMovementMode = null;
        }
    }

    public class WorldBossClassicMovementMode : MovementMode
    {
        private float leftBoundary;
        private float rightBoundary;

        public WorldBossClassicMovementMode(MovementModeData data) : base(data)
        {
        }

        public void SetRoadWidth(float width)
        {
            leftBoundary = -width / 2;
            rightBoundary = width / 2;
        }

        public override void ProcessPointerInput(Vector2 delta)
        {
            Position += new Vector3(delta.x, 0, 0);

            if (Position.x < leftBoundary)
            {
                Position = Position.SetX(leftBoundary);
            }
            else if (Position.x > rightBoundary)
            {
                Position = Position.SetX(rightBoundary);
            }
        }

        public override void Update()
        {
        }

        public override void UpdateOppositeMover(OppositeMover oppositeMover)
        {
            oppositeMover.SetMoveSpeed(false, 0f);
        }
    }

}