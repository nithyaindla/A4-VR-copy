using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SkiBall
{
    /// <summary>Scoring, ball bookkeeping, scoreboard, sounds and restart.</summary>
    public class SkiBallGame : MonoBehaviour
    {
        [HideInInspector] public SkiBallSetup setup;
        [HideInInspector] public Transform tray;
        [HideInInspector] public TextMesh scoreText, infoText;
        [HideInInspector] public Transform restartButton;
        public readonly List<SkiBallBall> balls = new List<SkiBallBall>();
        public readonly List<VRHand> hands = new List<VRHand>();

        public int ballsPerGame = 9;
        public int Score { get; private set; }
        public int BallsLeft { get; private set; }
        public bool GameOver => BallsLeft <= 0 && !AnyBallInPlay();

        int highScore;
        bool wasGameOver;
        float buttonCooldown;
        AudioSource audioSrc;
        AudioClip clipCount, clipGameOver;
        InputAction restartAction, debugThrowAction;

        void Start()
        {
            highScore = PlayerPrefs.GetInt("SkiBallHigh", 0);
            audioSrc = gameObject.AddComponent<AudioSource>();
            audioSrc.spatialBlend = 0f;
            clipCount = Tone(660, 0.08f, 0.25f);
            clipGameOver = Sweep(700, 250, 0.6f);

            // A / X button (either controller) or R key restarts once the game is over.
            restartAction = new InputAction("Restart", InputActionType.Button);
            restartAction.AddBinding("<XRController>/primaryButton");
            restartAction.AddBinding("<Keyboard>/r");
            restartAction.Enable();
            // Desktop testing without a headset: Space rolls a ball down the lane.
            debugThrowAction = new InputAction("DebugThrow", InputActionType.Button, "<Keyboard>/space");
            debugThrowAction.Enable();

            NewGame();
        }

        void OnDestroy()
        {
            restartAction?.Dispose();
            debugThrowAction?.Dispose();
        }

        public void NewGame()
        {
            Score = 0;
            BallsLeft = ballsPerGame;
            wasGameOver = false;
            for (int i = 0; i < balls.Count; i++) ReturnToTray(balls[i], i);
            RefreshBoard();
        }

        void Update()
        {
            buttonCooldown -= Time.deltaTime;
            if (restartAction.WasPressedThisFrame() && GameOver) NewGame();

            // Touch the green button with either hand to start over.
            if (restartButton != null && buttonCooldown <= 0)
            {
                foreach (var h in hands)
                {
                    if (h.Tracked && Vector3.Distance(h.transform.position, restartButton.position) < 0.08f)
                    {
                        buttonCooldown = 1.5f;
                        restartButton.localPosition += Vector3.down * 0.01f;
                        Invoke(nameof(ButtonUp), 0.25f);
                        h.Buzz(0.6f, 0.1f);
                        NewGame();
                        break;
                    }
                }
            }

            if (debugThrowAction.WasPressedThisFrame()) DebugThrow();

            if (GameOver && !wasGameOver)
            {
                wasGameOver = true;
                if (Score > highScore) { highScore = Score; PlayerPrefs.SetInt("SkiBallHigh", highScore); PlayerPrefs.Save(); }
                audioSrc.PlayOneShot(clipGameOver);
                RefreshBoard();
            }
        }

        void ButtonUp() { if (restartButton) restartButton.localPosition += Vector3.up * 0.01f; }

        public bool CanGrab => BallsLeft > 0;

        /// <summary>Called when a ball rolls past the start of the lane.</summary>
        public void CountThrow(SkiBallBall ball)
        {
            if (ball.counted || BallsLeft <= 0) return;
            ball.counted = true;
            BallsLeft--;
            RefreshBoard();
        }

        /// <summary>A counted ball finished: add points and send it back to the tray.</summary>
        public void Resolve(SkiBallBall ball, int points, Vector3 where)
        {
            if (!ball.counted || ball.held) return;
            Score += points;
            if (points > 0)
            {
                audioSrc.pitch = 0.8f + points / 100f;
                audioSrc.PlayOneShot(clipCount);
                FloatingText.Spawn("+" + points, where, points >= 100 ? new Color(1f, 0.3f, 0.3f) : new Color(1f, 0.9f, 0.3f));
            }
            else
            {
                FloatingText.Spawn("0", where, Color.gray);
            }
            ReturnToTray(ball, balls.IndexOf(ball));
            RefreshBoard();
        }

        public void ReturnToTray(SkiBallBall ball, int slot)
        {
            ball.ResetState();
            ball.Teleport(TraySpot(slot < 0 ? 0 : slot));
        }

        public Vector3 TraySpot(int i)
        {
            // Spread balls along the tray, nearest the player first.
            float z = -0.18f + (i % 4) * 0.095f;
            return tray.TransformPoint(new Vector3(0, setup.ballRadius + 0.005f, z));
        }

        public bool InTray(Vector3 p)
        {
            Vector3 l = tray.InverseTransformPoint(p);
            return Mathf.Abs(l.x) < 0.1f && Mathf.Abs(l.z) < 0.28f && l.y > -0.05f && l.y < 0.2f;
        }

        bool AnyBallInPlay()
        {
            foreach (var b in balls) if (b.counted) return true;
            return false;
        }

        void RefreshBoard()
        {
            if (scoreText == null) return;
            scoreText.text = "SCORE  " + Score;
            if (GameOver && BallsLeft <= 0 && wasGameOver)
                infoText.text = $"GAME OVER   HIGH {highScore}\nPress A / X or the green button";
            else
                infoText.text = $"BALLS LEFT  {BallsLeft}      HIGH  {highScore}";
        }

        void DebugThrow()
        {
            foreach (var b in balls)
            {
                if (b.held || b.counted || !CanGrab) continue;
                var lane = setup.laneFrame;
                b.Teleport(lane.TransformPoint(new Vector3(Random.Range(-0.05f, 0.05f), setup.ballRadius + 0.01f, 0.15f)));
                b.Body.linearVelocity = lane.TransformDirection(new Vector3(Random.Range(-0.05f, 0.05f), 0, Random.Range(2.6f, 4.2f)));
                return;
            }
        }

        // ---- tiny procedural sounds ----
        static AudioClip Tone(float freq, float dur, float vol)
        {
            int rate = 44100, n = (int)(rate * dur);
            var data = new float[n];
            for (int i = 0; i < n; i++)
            {
                float env = 1f - (float)i / n;
                data[i] = Mathf.Sin(2 * Mathf.PI * freq * i / rate) * env * vol;
            }
            var c = AudioClip.Create("tone", n, 1, rate, false);
            c.SetData(data, 0);
            return c;
        }

        static AudioClip Sweep(float f0, float f1, float dur)
        {
            int rate = 44100, n = (int)(rate * dur);
            var data = new float[n];
            float phase = 0;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / n;
                phase += 2 * Mathf.PI * Mathf.Lerp(f0, f1, t) / rate;
                data[i] = Mathf.Sign(Mathf.Sin(phase)) * 0.12f * (1 - t);
            }
            var c = AudioClip.Create("sweep", n, 1, rate, false);
            c.SetData(data, 0);
            return c;
        }
    }
}
