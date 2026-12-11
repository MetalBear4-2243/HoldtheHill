using System;
using System.Collections;
using System.Collections.Generic;
using HoldTheHill.Features.WorldMap;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;

namespace HoldTheHill.Features.Audio
{
    /// <summary>
    /// The World Map sounds of <see cref="SfxDirector"/>. When the map scene opens after a won fight, the
    /// fight's result (<see cref="MapBattleResult.LastResult"/>, read before the map clears it in its Start)
    /// plays a kingdom freed, a hex claimed or a wedge won. A hex the map selects on a click plays the
    /// select tick: each tile's <see cref="HexTile.Clicked"/> is heard after the map's own handler, so the
    /// tile already shows whether it was selected. Listens only; no World Map file is changed.
    /// </summary>
    internal sealed class MapSfxListener
    {
        private readonly Action<SfxEvent> _play;
        private readonly MonoBehaviour _host;
        private readonly List<HexTile> _tiles = new List<HexTile>();
        private readonly List<GameObject> _roots = new List<GameObject>();
        private Coroutine _hooking;

        /// <param name="host">Runs the one-frame wait for the map to build its tiles.</param>
        public MapSfxListener(Action<SfxEvent> play, MonoBehaviour host)
        {
            _play = play;
            _host = host;
        }

        public void Enable()
        {
            SceneManager.sceneLoaded += HandleSceneLoaded;
            SceneManager.sceneUnloaded += HandleSceneUnloaded;
        }

        public void Disable()
        {
            SceneManager.sceneLoaded -= HandleSceneLoaded;
            SceneManager.sceneUnloaded -= HandleSceneUnloaded;
            if (_hooking != null && _host != null)
            {
                _host.StopCoroutine(_hooking);
            }

            _hooking = null;
            UnhookTiles();
        }

        // Raised after the scene's Awake and OnEnable, before its Start.
        private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (Find<WorldMapScreen>(scene) == null)
            {
                return;
            }

            PlayFightResult();
            if (_hooking != null)
            {
                _host.StopCoroutine(_hooking);
            }

            _hooking = _host.StartCoroutine(HookTilesAfterStart(scene));
        }

        private void HandleSceneUnloaded(Scene scene)
        {
            // The map's tiles went with it.
            for (int i = _tiles.Count - 1; i >= 0; i--)
            {
                if (_tiles[i] == null)
                {
                    _tiles.RemoveAt(i);
                }
            }
        }

        private void PlayFightResult()
        {
            if (!MapBattleResult.HasLast)
            {
                return;
            }

            FightResult result = MapBattleResult.LastResult;
            if (!string.IsNullOrEmpty(result.FreedKingdom))
            {
                _play(SfxEvent.MapKingdomFreed);
            }
            else if (result.Claimed)
            {
                _play(SfxEvent.MapHexClaimed);
            }
            else if (result.Recorded)
            {
                _play(SfxEvent.MapWedgeWon);
            }
        }

        private IEnumerator HookTilesAfterStart(Scene scene)
        {
            // WorldMapScreen builds the tiles and hooks its own click handler in Start.
            yield return null;
            _hooking = null;

            UnhookTiles();
            HexMapView view = scene.isLoaded ? Find<HexMapView>(scene) : null;
            if (view == null)
            {
                yield break;
            }

            for (int i = 0; i < view.Tiles.Count; i++)
            {
                HexTile tile = view.Tiles[i];
                if (tile != null)
                {
                    tile.Clicked += HandleTileClicked;
                    _tiles.Add(tile);
                }
            }
        }

        private void UnhookTiles()
        {
            for (int i = 0; i < _tiles.Count; i++)
            {
                if (_tiles[i] != null)
                {
                    _tiles[i].Clicked -= HandleTileClicked;
                }
            }

            _tiles.Clear();
        }

        private void HandleTileClicked(HexTile tile)
        {
            // The map ignores a click that lands on its UI (OnMouseDown fires through UI); so does this.
            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
            {
                return;
            }

            if (tile != null && tile.Look.Selected)
            {
                _play(SfxEvent.MapHexSelect);
            }
        }

        private T Find<T>(Scene scene) where T : Component
        {
            if (!scene.IsValid())
            {
                return null;
            }

            scene.GetRootGameObjects(_roots);
            T found = null;
            for (int i = 0; i < _roots.Count && found == null; i++)
            {
                found = _roots[i].GetComponentInChildren<T>(true);
            }

            _roots.Clear();
            return found;
        }
    }
}
