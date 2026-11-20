using System;
using System.Collections.Generic;
using UnityEngine;

namespace HexStrategy.App.View
{
    /// <summary>
    /// Generates clean fallback 2D Sprites (Pointy-Top hex tile, ring highlight, and unit emblem)
    /// when Inspector Sprite assets are not yet assigned. Disposes owned textures cleanly on demand.
    /// </summary>
    internal sealed class ProceduralHexSpriteFactory : IDisposable
    {
        private readonly List<Texture2D> _ownedTextures = new List<Texture2D>();
        private readonly List<Sprite> _ownedSprites = new List<Sprite>();

        private Sprite _hexFillSprite;
        private Sprite _unitDiscSprite;
        private Sprite _solidRectSprite;

        public Sprite GetHexFillSprite()
        {
            if (_hexFillSprite == null)
            {
                _hexFillSprite = CreatePointyHexSprite(128, 148);
            }

            return _hexFillSprite;
        }

        public Sprite GetUnitDiscSprite()
        {
            if (_unitDiscSprite == null)
            {
                _unitDiscSprite = CreateDiscSprite(96);
            }

            return _unitDiscSprite;
        }

        public Sprite GetSolidRectSprite()
        {
            if (_solidRectSprite == null)
            {
                var tex = new Texture2D(4, 4, TextureFormat.RGBA32, mipChain: false);
                var pixels = new Color[16];
                for (int i = 0; i < pixels.Length; i++)
                {
                    pixels[i] = Color.white;
                }

                tex.SetPixels(pixels);
                tex.Apply();
                _ownedTextures.Add(tex);

                _solidRectSprite = Sprite.Create(
                    tex,
                    new Rect(0, 0, 4, 4),
                    new Vector2(0.5f, 0.5f),
                    pixelsPerUnit: 4f);
                _ownedSprites.Add(_solidRectSprite);
            }

            return _solidRectSprite;
        }

        public void Dispose()
        {
            for (int i = 0; i < _ownedSprites.Count; i++)
            {
                if (_ownedSprites[i] != null)
                {
                    UnityEngine.Object.Destroy(_ownedSprites[i]);
                }
            }

            for (int i = 0; i < _ownedTextures.Count; i++)
            {
                if (_ownedTextures[i] != null)
                {
                    UnityEngine.Object.Destroy(_ownedTextures[i]);
                }
            }

            _ownedSprites.Clear();
            _ownedTextures.Clear();
            _hexFillSprite = null;
            _unitDiscSprite = null;
            _solidRectSprite = null;
        }

        private Sprite CreatePointyHexSprite(int width, int height)
        {
            var tex = new Texture2D(width, height, TextureFormat.RGBA32, mipChain: false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;

            float halfW = width * 0.5f;
            float halfH = height * 0.5f;
            float radiusX = halfW * 0.96f;
            float radiusY = halfH * 0.96f;

            var pixels = new Color[width * height];
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    float nx = Mathf.Abs((x + 0.5f - halfW) / radiusX);
                    float ny = Mathf.Abs((y + 0.5f - halfH) / radiusY);

                    bool inside = nx <= 1.0f && (ny + 0.5f * nx) <= 1.0f;
                    bool isBorder = inside && (nx > 0.91f || (ny + 0.5f * nx) > 0.92f);

                    if (!inside)
                    {
                        pixels[y * width + x] = Color.clear;
                    }
                    else if (isBorder)
                    {
                        pixels[y * width + x] = new Color(0.82f, 0.82f, 0.82f, 1f);
                    }
                    else
                    {
                        pixels[y * width + x] = Color.white;
                    }
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();
            _ownedTextures.Add(tex);

            float pixelsPerUnit = height * 0.5f;
            Sprite sprite = Sprite.Create(
                tex,
                new Rect(0, 0, width, height),
                new Vector2(0.5f, 0.5f),
                pixelsPerUnit);
            _ownedSprites.Add(sprite);
            return sprite;
        }

        private Sprite CreateDiscSprite(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, mipChain: false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;

            float center = size * 0.5f;
            float outerRadius = center * 0.92f;
            float innerRadius = center * 0.78f;

            var pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x + 0.5f - center;
                    float dy = y + 0.5f - center;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);

                    if (dist > outerRadius)
                    {
                        pixels[y * size + x] = Color.clear;
                    }
                    else if (dist > innerRadius)
                    {
                        pixels[y * size + x] = new Color(0.95f, 0.95f, 0.95f, 1f);
                    }
                    else
                    {
                        pixels[y * size + x] = Color.white;
                    }
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();
            _ownedTextures.Add(tex);

            Sprite sprite = Sprite.Create(
                tex,
                new Rect(0, 0, size, size),
                new Vector2(0.5f, 0.5f),
                size);
            _ownedSprites.Add(sprite);
            return sprite;
        }
    }
}
