using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace KnotLoose
{
    /// <summary>
    /// One rope on the deck: shadow, ink outline, colour body with its twist pattern, arrowhead tip and the loop over its
    /// bollard. It slides along its <see cref="RopePath"/> when pulled, twitches and snaps back when blocked, and can
    /// shimmer (hint), flash (it blocked a pull) or show the remote's focus ring.
    /// </summary>
    public class RopeView : MonoBehaviour
    {
        public int Index { get; private set; }
        public RopePath Path { get; private set; }
        public int ColorIndex { get; private set; }
        public bool Busy { get; private set; }

        private Mesh _mesh;
        private MeshRenderer _renderer;
        private readonly MeshBuilder _mb = new MeshBuilder();
        private readonly List<Vector2> _slice = new List<Vector2>();
        private float _offset;          // how far the rope has slid along its path
        private float _fade = 1;        // fades out as it leaves
        private float _flash;           // 0..1: red flash (it blocked a pull)
        private float _focus;           // 0..1: gold ring (remote / keyboard cursor)
        private bool _shimmer;          // the "this one can move" hint
        private bool _onBollard = true;
        private bool _wet;
        private float _swell;           // 0..1: the wet rope just swelled (it fattens, then settles)

        public void Init(int index, RopePath path, int colorIndex, int sortingOrder)
        {
            Index = index;
            Path = path;
            ColorIndex = colorIndex;
            _mesh = new Mesh { name = $"Rope {index}" };
            _mesh.MarkDynamic();
            gameObject.AddComponent<MeshFilter>().sharedMesh = _mesh;
            _renderer = gameObject.AddComponent<MeshRenderer>();
            _renderer.sharedMaterial = Art.Material;
            _renderer.sortingOrder = sortingOrder;
            Rebuild();
        }

        public bool Shimmer { set { if (_shimmer != value) { _shimmer = value; Rebuild(); } } }

        // Redrawn when it changes: Update only redraws while the halo is on, so switching it off must clear it here
        // (otherwise the old halo stays drawn and a new one appears on each rope the cursor visits).
        public bool Focused { set { float f = value ? 1 : 0; if (_focus != f) { _focus = f; Rebuild(); } } }

        /// <summary>How far the rope has slid along its path (dragged by a linked rope, or being pulled).</summary>
        public float Offset => _offset;

        /// <summary>The rope's middle as it lies now.</summary>
        public Vector2 Middle => Path.At(_offset + Path.Length * 0.5f);

        /// <summary>A linked rope's tail is tied to its leader, not looped over a bollard.</summary>
        public bool OnBollard { set { _onBollard = value; Rebuild(); } }

        /// <summary>Dragged along its path by its leader: slides to <paramref name="toOffset"/> with a tug.</summary>
        public IEnumerator Drag(float toOffset)
        {
            Busy = true;
            float from = _offset;
            yield return Tween.Run(0.35f, e => { _offset = Mathf.LerpUnclamped(from, toOffset, e); Rebuild(); }, Tween.EaseOutBack);
            _offset = toOffset;
            Rebuild();
            Busy = false;
        }

        /// <summary>A wet rope (from level 46): bluer, with drops of water along it.</summary>
        public bool Wet { set { if (_wet != value) { _wet = value; Rebuild(); } } }

        /// <summary>The wet rope swelled: it fattens and flashes, then settles.</summary>
        public IEnumerator Swell()
        {
            yield return Tween.Run(0.6f, e => { _swell = Mathf.Sin(e * Mathf.PI); _flash = 1f - e; Rebuild(); }, t => t);
            _swell = 0;
            _flash = 0;
            Rebuild();
        }

        private void Update()
        {
            if (_shimmer || _flash > 0 || _focus > 0 || _swell > 0) Rebuild();
        }

        private void Rebuild()
        {
            _mb.Clear();
            float len = Path.Length;
            Path.Slice(_offset, _offset + len, _slice);
            var color = Art.Rope(ColorIndex);
            var ink = Art.Ink;
            if (_flash > 0) ink = Color.Lerp(ink, Art.Red, _flash * (0.5f + 0.5f * Mathf.Sin(Time.time * 30f)));
            if (_shimmer && !MotionPrefs.Reduced)
                color = Color.Lerp(color, Color.white, 0.25f * (0.5f + 0.5f * Mathf.Sin(Time.time * 4f)));
            if (_wet) color = Color.Lerp(color, Art.Hex("3B8FD9"), 0.28f);
            float fat = 1f + 0.35f * _swell;
            float a = _fade;

            // Soft shadow on the deck (and on any rope underneath), then the ink outline, then the coloured body.
            _mb.Strip(_slice, Art.InkWidth, new Color(ink.r, ink.g, ink.b, 0.22f * a), -1, 0, new Vector2(Art.ShadowOffset, -Art.ShadowOffset));
            if (_focus > 0)
            {
                // The remote's cursor: a wide, gently pulsing gold halo round the whole rope.
                float pulse = MotionPrefs.Reduced ? 1f : 0.75f + 0.25f * Mathf.Sin(Time.time * 5f);
                _mb.Strip(_slice, Art.InkWidth + 0.34f, Art.WithAlpha(Art.Ink, 0.9f * a), -1);
                _mb.Strip(_slice, Art.InkWidth + 0.26f, Art.WithAlpha(UiFactory.FocusColor, pulse * a), -1);
            }
            _mb.Strip(_slice, Art.InkWidth * fat, Art.WithAlpha(ink, a), -1);
            if (_onBollard)
            {
                // The tail's loop round its bollard (the bollard itself is drawn by the board, above every rope).
                var tail = _slice[0];
                _mb.Ring(tail, Art.BollardRadius * 0.85f, Art.BollardRadius + 0.13f, Art.WithAlpha(ink, a));
                _mb.Ring(tail, Art.BollardRadius, Art.BollardRadius + 0.08f, Art.WithAlpha(color, a));
            }
            _mb.Strip(_slice, Art.BodyWidth * fat, Art.WithAlpha(color, a), ColorIndex % Art.Ropes.Length, _offset);
            // A soft sheen along the rope, lit from the top left like the rest of the art.
            _mb.Strip(_slice, Art.BodyWidth * 0.22f, Art.WithAlpha(Color.white, 0.28f * a), -1, 0, new Vector2(-0.035f, 0.045f));
            if (_wet)
            {
                // Drops of water along the rope.
                for (float s = 0.35f; s < len - 0.2f; s += 0.75f)
                {
                    var p = Path.At(_offset + s) + new Vector2(0.03f, 0.05f);
                    _mb.Disc(p, 0.085f, Art.WithAlpha(Art.Ink, 0.8f * a), 12);
                    _mb.Disc(p, 0.06f, Art.WithAlpha(Art.Hex("BFE6FF"), a), 12);
                    _mb.Disc(p + new Vector2(-0.02f, 0.02f), 0.022f, Art.WithAlpha(Color.white, a), 8);
                }
            }

            // Arrowhead at the tip, pointing along the rope.
            var tip = _slice[_slice.Count - 1];
            var dir = (tip - _slice[Mathf.Max(0, _slice.Count - 4)]).normalized;
            if (dir.sqrMagnitude < 0.5f) dir = Path.TipDir;
            Arrow(tip, dir, Art.ArrowLength + 0.1f, Art.ArrowWidth + 0.14f, Art.WithAlpha(ink, a), 0.05f);
            Arrow(tip, dir, Art.ArrowLength, Art.ArrowWidth, Art.WithAlpha(color, a), 0.02f);
            _mb.ApplyTo(_mesh);
        }

        private void Arrow(Vector2 tip, Vector2 dir, float length, float width, Color c, float back)
        {
            var n = new Vector2(-dir.y, dir.x);
            var basePt = tip - dir * back;
            _mb.Polygon(new[] { basePt + dir * length, basePt + n * width * 0.5f, basePt - n * width * 0.5f }, c);
        }

        /// <summary>
        /// Slides off along its path and out of its lane, then fades. <paramref name="done"/> runs as it leaves.
        /// <paramref name="backwards"/>: tail first, out past its bollard (a pulley ahead).
        /// </summary>
        public IEnumerator Pull(float boardExitDistance, Action done, bool backwards = false)
        {
            Busy = true;
            _onBollard = false;
            float start = _offset;
            float travel = backwards ? -(Path.Length + boardExitDistance + 1.5f) : Path.Length + boardExitDistance + 1.5f - start;
            float duration = Mathf.Clamp(0.35f + Mathf.Abs(travel) * 0.025f, 0.4f, 0.75f);
            yield return Tween.Run(duration, e =>
            {
                _offset = start + travel * e;
                _fade = 1f - Mathf.InverseLerp(0.7f, 1f, e);
                Rebuild();
            }, Tween.EaseInCubic);
            done?.Invoke();
            Destroy(gameObject);
        }

        /// <summary>A short slide towards the exit, then a springy snap back.</summary>
        public IEnumerator SnapBack()
        {
            Busy = true;
            const float reach = 0.32f;
            float rest = _offset;
            yield return Tween.Run(0.09f, e => { _offset = rest + reach * e; Rebuild(); }, Tween.EaseOutCubic);
            yield return Tween.Run(0.32f, e =>
            {
                // Damped spring back to rest.
                _offset = rest + reach * Mathf.Exp(-5f * e) * Mathf.Cos(e * Mathf.PI * 2.5f);
                Rebuild();
            }, t => t);
            _offset = rest;
            Rebuild();
            Busy = false;
        }

        /// <summary>Flashes the outline red a few times: this rope is what blocked the pull.</summary>
        public IEnumerator Flash()
        {
            yield return Tween.Run(0.7f, e => _flash = 1f - e, t => t);
            _flash = 0;
            Rebuild();
        }

        /// <summary>The Snip booster: the rope fades away where it lies.</summary>
        public IEnumerator Cut(Action done)
        {
            Busy = true;
            _onBollard = false;
            yield return Tween.Run(0.35f, e => { _fade = 1 - e; Rebuild(); }, Tween.EaseOutCubic);
            done?.Invoke();
            Destroy(gameObject);
        }

        private void OnDestroy()
        {
            if (_mesh) Destroy(_mesh);
        }
    }
}
