using UnityEngine;

namespace SnowRush.UI
{
    /// <summary>Forme d'une particule de l'interface.</summary>
    public enum UiParticleShape
    {
        /// <summary>Petit rectangle coloré qui tourne et retombe.</summary>
        Confetti,
        /// <summary>Lueur douce qui s'éteint sur place (image « glow »).</summary>
        Sparkle,
        /// <summary>Pièce qui jaillit et retombe (image « coin »).</summary>
        Coin,
        /// <summary>Gemme qui jaillit et retombe (image « gem »).</summary>
        Gem,
    }

    /// <summary>
    /// Particules de l'interface (confettis d'un record, étincelles d'un coffre, pièces qui jaillissent). Réservoir fixe :
    /// rien n'est alloué pendant le jeu ; au-delà de la capacité, les plus anciennes sont remplacées.
    /// </summary>
    public sealed class UiParticles
    {
        private struct Particle
        {
            public Vector2 Position, Velocity;
            public float Rotation, Spin, Size, Age, Life, Gravity;
            public Color Color;
            public UiParticleShape Shape;
        }

        /// <summary>Couleurs des confettis par défaut : jaune, bleu ciel, blanc, violet, vert.</summary>
        public static readonly Color[] Festive =
        {
            UiTheme.Yellow, UiTheme.Sky, Color.white, UiTheme.Gem, UiTheme.Green, UiTheme.Orange,
        };

        private readonly Particle[] _particles;
        private int _count;
        private int _next;
        private uint _seed = 0x9e3779b9u;

        public UiParticles(int capacity = 160)
        {
            _particles = new Particle[Mathf.Max(8, capacity)];
        }

        public bool Alive => _count > 0;

        public void Clear()
        {
            _count = 0;
            _next = 0;
        }

        /// <summary>
        /// Gerbe de <paramref name="count"/> particules depuis <paramref name="at"/>, lancées vers le haut dans un cône
        /// (<paramref name="spread"/> en degrés autour de la verticale ; 360 : dans toutes les directions).
        /// </summary>
        public void Burst(Vector2 at, int count, UiParticleShape shape, float speed = 900f, float spread = 120f, Color[] palette = null,
                          float size = 22f, float life = 1.4f)
        {
            palette ??= Festive;
            for (int i = 0; i < count; i++)
            {
                float angle = (Random01() - 0.5f) * spread * Mathf.Deg2Rad;
                float v = speed * Mathf.Lerp(0.45f, 1f, Random01());
                var p = new Particle
                {
                    Position = at + new Vector2((Random01() - 0.5f) * 30f, (Random01() - 0.5f) * 30f),
                    Velocity = new Vector2(Mathf.Sin(angle) * v, -Mathf.Cos(angle) * v), // y vers le bas à l'écran
                    Rotation = Random01() * 360f,
                    Spin = (Random01() - 0.5f) * 900f,
                    Size = size * Mathf.Lerp(0.7f, 1.3f, Random01()),
                    Life = life * Mathf.Lerp(0.75f, 1.15f, Random01()),
                    Color = palette[(int)(Random01() * palette.Length) % palette.Length],
                    Shape = shape,
                    Gravity = shape == UiParticleShape.Sparkle ? 0f : shape == UiParticleShape.Confetti ? 1300f : 1900f,
                };
                if (shape == UiParticleShape.Sparkle) p.Velocity *= 0.25f;
                Add(p);
            }
        }

        private void Add(in Particle p)
        {
            if (_count < _particles.Length)
            {
                _particles[_count++] = p;
                return;
            }
            _particles[_next] = p; // plein : la plus ancienne place est reprise
            _next = (_next + 1) % _particles.Length;
        }

        public void Update(float dt)
        {
            dt = Mathf.Min(dt, 0.05f);
            for (int i = _count - 1; i >= 0; i--)
            {
                ref var p = ref _particles[i];
                p.Age += dt;
                if (p.Age >= p.Life)
                {
                    _particles[i] = _particles[--_count];
                    continue;
                }
                p.Velocity.y += p.Gravity * dt;
                float drag = p.Shape == UiParticleShape.Confetti ? 1.6f : 0.6f;
                p.Velocity *= Mathf.Max(0f, 1f - drag * dt);
                p.Position += p.Velocity * dt;
                p.Rotation += p.Spin * dt;
            }
            if (_next >= _count) _next = 0;
        }

        public void Draw(UiCanvas ui)
        {
            for (int i = 0; i < _count; i++)
            {
                var p = _particles[i];
                float t = p.Age / p.Life;
                float alpha = Mathf.Clamp01((1f - t) * 3f);
                switch (p.Shape)
                {
                    case UiParticleShape.Confetti:
                        ui.PushRotation(p.Rotation, p.Position);
                        // Le confetti « tourne sur lui-même » : sa largeur bat comme une feuille qui tombe.
                        float w = p.Size * (0.35f + 0.65f * Mathf.Abs(Mathf.Sin(p.Rotation * 0.05f)));
                        ui.Fill(UiCanvas.Centered(p.Position, w, p.Size * 0.55f), UiCanvas.WithAlpha(p.Color, alpha), 2f);
                        ui.PopRotation();
                        break;
                    case UiParticleShape.Sparkle:
                        float s = p.Size * (0.6f + 0.8f * Mathf.Sin(t * Mathf.PI));
                        ui.Image(UiCanvas.Centered(p.Position, s, s), "glow", UiCanvas.WithAlpha(p.Color, alpha), UiFit.Stretch);
                        break;
                    default:
                        ui.PushRotation(p.Rotation * 0.2f, p.Position);
                        ui.Image(UiCanvas.Centered(p.Position, p.Size, p.Size), p.Shape == UiParticleShape.Coin ? "coin" : "gem",
                                 UiCanvas.WithAlpha(Color.white, alpha), UiFit.Contain);
                        ui.PopRotation();
                        break;
                }
            }
        }

        private float Random01()
        {
            // xorshift32 : rapide, sans allocation, suffisant pour des effets visuels.
            _seed ^= _seed << 13;
            _seed ^= _seed >> 17;
            _seed ^= _seed << 5;
            return (_seed & 0xFFFFFF) / 16777216f;
        }
    }
}
