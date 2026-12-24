using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace UCQ.Editor
{
    [InitializeOnLoad]
    internal static class CombatGizmos
    {
        private const string Show = "Tools/UCQ/判定を表示";
        private const string Labels = "Tools/UCQ/判定名を表示";
        private const string Preview = "Tools/UCQ/攻撃プレビュー/";
        private const string First = Preview + "1段目";
        private const string Second = Preview + "2段目";
        private const string Third = Preview + "3段目";
        private const string StageKey = "UCQ.Combat.PreviewStage";

        private static readonly Color Attack = new Color32(255, 70, 76, 255);
        private static readonly Color Body = new Color32(65, 230, 128, 255);
        private static readonly Color Weapon = new Color32(68, 163, 255, 255);
        private static readonly HashSet<Hurtbox> Extensions = new HashSet<Hurtbox>();
        private static readonly Vector3[] Corners = new Vector3[5];
        private static GUIStyle labelStyle;

        static CombatGizmos()
        {
            SceneView.duringSceneGui += OnSceneGUI;
        }

        private static AttackStage PreviewStage =>
            (AttackStage)SessionState.GetInt(StageKey, (int)AttackStage.First);

        [MenuItem(Show, false, 100)]
        private static void ToggleShow() => Toggle(Show);
        [MenuItem(Labels, false, 101)]
        private static void ToggleLabels() => Toggle(Labels);
        [MenuItem(First, false, 102)]
        private static void PreviewFirst() => SetStage(AttackStage.First);
        [MenuItem(Second, false, 103)]
        private static void PreviewSecond() => SetStage(AttackStage.Second);
        [MenuItem(Third, false, 104)]
        private static void PreviewThird() => SetStage(AttackStage.Third);

        [MenuItem(Show, true)]
        [MenuItem(Labels, true)]
        [MenuItem(First, true)]
        [MenuItem(Second, true)]
        [MenuItem(Third, true)]
        private static bool CheckMenu(MenuCommand command)
        {
            Menu.SetChecked(Show, SessionState.GetBool(Show, true));
            Menu.SetChecked(Labels, SessionState.GetBool(Labels, true));
            Menu.SetChecked(First, PreviewStage == AttackStage.First);
            Menu.SetChecked(Second, PreviewStage == AttackStage.Second);
            Menu.SetChecked(Third, PreviewStage == AttackStage.Third);
            return true;
        }

        private static void Toggle(string key)
        {
            SessionState.SetBool(key, !SessionState.GetBool(key, true));
            SceneView.RepaintAll();
        }

        private static void SetStage(AttackStage stage)
        {
            SessionState.SetInt(StageKey, (int)stage);
            SceneView.RepaintAll();
        }

        private struct Shape
        {
            public Vector3 center, x, y;
            public float radius;
            public Color color;
            public bool solid;
            public string label;
            public int labelSide;
        }

        private static readonly List<Shape> Shapes = new List<Shape>();

        private static void OnSceneGUI(SceneView view)
        {
            if (Event.current?.type != EventType.Repaint) return;
            Collect(view);
            if (Shapes.Count == 0) return;

            CompareFunction previous = Handles.zTest;
            try
            {
                Handles.zTest = CompareFunction.Always;
                using (new Handles.DrawingScope(Color.white, Matrix4x4.identity))
                {
                    foreach (var shape in Shapes) DrawShape(shape);
                    if (SessionState.GetBool(Labels, true))
                    {
                        foreach (var shape in Shapes)
                        {
                            float height = shape.radius + Mathf.Abs(shape.x.y) + Mathf.Abs(shape.y.y);
                            DrawLabel(shape.center + Vector3.up * (shape.labelSide * height), shape.label, shape.color);
                        }
                    }
                }
            }
            finally
            {
                Handles.zTest = previous;
            }
        }

        private static void Collect(SceneView view)
        {
            Shapes.Clear();
            if (!view.drawGizmos || !SessionState.GetBool(Show, true)) return;

            var stage = StageUtility.GetCurrentStageHandle();
            Extensions.Clear();
            foreach (var hit in stage.FindComponentsOfType<Hitbox>())
            {
                // 名前や初期状態ではなく、攻撃と連動する参照から色を決める。
                if (hit.ExtendedHurtbox != null) Extensions.Add(hit.ExtendedHurtbox);
                if (!Visible(hit, view) || !hit.TryGetComponent(out Collider2D col)) continue;

                bool playing = Application.IsPlaying(hit);
                if (playing && (!hit.IsAttacking || !col.enabled)) continue;
                if (!playing && col is CircleCollider2D)
                {
                    var player = hit.GetComponentInParent<PlayerController>();
                    if (player != null && player.TryGetAttackPreview(hit, PreviewStage, out var offset, out var radius))
                    {
                        AddCircle(col.transform, offset, radius, Attack, false, AttackName(PreviewStage), 1);
                        continue;
                    }
                }
                AddCollider(col, Attack, playing, playing ? AttackName(hit.ActiveStage) : "攻撃", 1);
            }

            foreach (var hurt in stage.FindComponentsOfType<Hurtbox>())
            {
                if (!Visible(hurt, view) || !hurt.TryGetComponent(out Collider2D col)) continue;
                bool playing = Application.IsPlaying(hurt);
                if (playing && !hurt.IsReceiving) continue;
                bool weapon = Extensions.Contains(hurt);
                bool blocked = playing && hurt.Receiver.IsDamageBlocked;
                string label = weapon ? (blocked ? "武器・爪（無敵）" : "武器・爪") : (blocked ? "本体（無敵）" : "本体");
                AddCollider(col, weapon ? Weapon : Body, !blocked && (playing || !weapon), label, weapon ? 0 : -1);
            }
            Extensions.Clear();
        }

        private static bool Visible(Behaviour box, SceneView view)
        {
            return box.isActiveAndEnabled
                && StageUtility.IsGameObjectRenderedByCamera(box.gameObject, view.camera)
                && !SceneVisibilityManager.instance.IsHidden(box.gameObject);
        }

        private static string AttackName(AttackStage stage) => stage switch
        {
            AttackStage.First => "攻撃 1段目",
            AttackStage.Second => "攻撃 2段目",
            AttackStage.Third => "攻撃 3段目",
            _ => "攻撃"
        };

        private static void AddCollider(Collider2D col, Color color, bool solid, string label, int side)
        {
            Transform t = col.transform;
            if (col is CircleCollider2D circle)
            {
                AddCircle(t, circle.offset, circle.radius, color, solid, label, side);
            }
            else if (col is BoxCollider2D box)
            {
                // 無効なColliderのboundsは空になるため、ローカル形状からワールド座標を求める。
                Shapes.Add(new Shape
                {
                    center = t.TransformPoint(box.offset),
                    x = t.TransformVector(Vector3.right * (box.size.x * 0.5f)),
                    y = t.TransformVector(Vector3.up * (box.size.y * 0.5f)),
                    color = color, solid = solid, label = label, labelSide = side
                });
            }
        }

        private static void AddCircle(Transform t, Vector2 offset, float radius, Color color,
            bool solid, string label, int side)
        {
            Vector3 scale = t.lossyScale;
            radius *= Mathf.Max(Mathf.Abs(scale.x), Mathf.Abs(scale.y));
            if (radius <= 0f) return;
            Shapes.Add(new Shape
            {
                center = t.TransformPoint(offset), radius = radius,
                color = color, solid = solid, label = label, labelSide = side
            });
        }

        private static void DrawShape(Shape shape)
        {
            Vector3 c = shape.center;
            if (shape.radius > 0f)
            {
                if (shape.solid)
                {
                    using (new Handles.DrawingScope(Fill(shape.color)))
                        Handles.DrawSolidDisc(c, Vector3.forward, shape.radius);
                }
                using (new Handles.DrawingScope(shape.color))
                    Handles.DrawWireDisc(c, Vector3.forward, shape.radius, 2f);
                return;
            }

            Corners[0] = Corners[4] = c - shape.x - shape.y;
            Corners[1] = c - shape.x + shape.y;
            Corners[2] = c + shape.x + shape.y;
            Corners[3] = c + shape.x - shape.y;
            if (shape.solid)
            {
                using (new Handles.DrawingScope(Fill(shape.color)))
                    Handles.DrawAAConvexPolygon(Corners[0], Corners[1], Corners[2], Corners[3]);
            }
            using (new Handles.DrawingScope(shape.color))
                Handles.DrawAAPolyLine(3f, Corners);
        }

        private static Color Fill(Color color) => new Color(color.r, color.g, color.b, 0.16f);

        private static void DrawLabel(Vector3 point, string text, Color color)
        {
            if (text == null) return;
            labelStyle ??= new GUIStyle(EditorStyles.helpBox)
            {
                fontSize = 11,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter
            };
            labelStyle.normal.textColor = color;
            Handles.Label(point, text, labelStyle);
        }
    }
}
