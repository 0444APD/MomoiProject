// 대화 무대에 서는 인물의 그림 · 키. 인물 ID = 프로젝트의 캐릭터 DB 항목 ID다 — 그 DB 종류가 IStoryCharacter를 구현한다(틀: Templates/Dialogue/CharacterData.cs.txt).
// 무대 · 미리보기 · 편집기의 고르는 칸이 StoryCharacters로 찾는다(플레이 밖에서도 — 무대에는 GameApi가 없다). 구현한 종류가 없으면 인물은 자리용 색 상자 + 이름표로 선다.
using System;
using System.Collections.Generic;
using GBible.Data;
using UnityEngine;

namespace GBible.Dialogue
{
    public interface IStoryCharacter
    {
        string Id { get; }
        // 표정 ID의 그림(비우면 기본 표정, 없는 ID면 null).
        Sprite SpriteOf(string expression);
        // 고를 수 있는 표정 ID(편집기의 고르는 칸).
        IEnumerable<string> ExpressionIds { get; }
        // cm. 0이면 DB › 이야기 설정의 '기준 키'.
        float Height { get; }
        // 스탠딩 그림에서 발부터 머리 꼭대기까지가 그림 높이의 몇 배인가.
        float PictureHeight { get; }
    }

    // 캐릭터 ID → 항목. GameDatabase(Resources)에서 읽는다. 항목 목록이 바뀌면(수 · 못 찾음) 다시 모은다. 읽기 캐시라 게임 값이 아니다.
#if UNITY_6000_7_OR_NEWER
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
    public static class StoryCharacters
    {
        static GameDatabase _database;
        static readonly Dictionary<string, IStoryCharacter> Map = new Dictionary<string, IStoryCharacter>(StringComparer.Ordinal);
        static int _count = -1;
        static float _rebuiltAt = -10f;

        public static IStoryCharacter Find(string id)
        {
            if (string.IsNullOrEmpty(id) || !Load()) return null;
            if (_count != _database.Entries.Count) Rebuild();
            if (Map.TryGetValue(id, out var found) && found != null && found.Id == id) return found;
            // 못 찾음: 이름이 바뀌었거나 새로 생겼을 수 있다(1초에 한 번까지만 다시 모은다).
            if (Time.realtimeSinceStartup - _rebuiltAt < 1f) return null;
            Rebuild();
            return Map.TryGetValue(id, out found) ? found : null;
        }

        public static IEnumerable<IStoryCharacter> All()
        {
            if (!Load()) yield break;
            foreach (var entry in _database.Entries)
                if (entry is IStoryCharacter character && !string.IsNullOrEmpty(character.Id))
                    yield return character;
        }

        static bool Load()
        {
            if (_database == null) _database = GameDatabase.Load();
            return _database != null;
        }

        static void Rebuild()
        {
            Map.Clear();
            _count = _database.Entries.Count;
            _rebuiltAt = Time.realtimeSinceStartup;
            foreach (var character in All()) Map[character.Id] = character;
        }
    }
}
