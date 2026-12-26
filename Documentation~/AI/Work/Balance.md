# 값 밸런싱

숫자를 바꾸거나 이상한 숫자를 찾는 일의 규칙이다. 밸런싱 값은 개발자가 바꿀 수 있는 데이터 전부다(`Modules/Naming.md` 2절).

## 1. 바꿀 때

- [필수] 개발자가 숫자를 말하면 그대로 넣는다. 느낌을 말하면 플레이어가 겪는 값(몇 대에 죽나 · 몇 판에 하나 사나)이 지금 얼마인지 먼저 셈하고, 그것이 달라지는 만큼 바꾼다. 체력 숫자만 바뀌고 맞는 횟수가 그대로면 바꾸지 않은 것과 같다. 셈하거나 재지 못한 것은 지어내지 않고 못 쟀다고 말한다.
- 셈해 보니 이미 말한 쪽과 반대면 숫자 문제가 아니다(판정 · 연출 · 에러). 값을 바꾸지 않고 까닭을 찾는다.
- [필수] 좁은 값부터 바꾼다. 여럿이 함께 쓰는 값(플레이어의 피해 · 전체 배율)이면 무엇이 함께 바뀌는지 알린다.
- 등급 · 단계의 차례(일반 < 정예 < 보스)가 뒤집히거나 개발자가 정한 기준(3절)을 벗어나면 넣기 전에 묻는다.
- 코드에 적힌 숫자면 지금 숫자 그대로 DB로 옮긴 뒤에 바꾼다. 하나의 것이면 그 항목의 칸, 여럿이 함께 쓰면 밸런싱 값(`Modules/Naming.md` 5절).
- 알릴 것: 앞 값 → 새 값, 플레이어가 겪는 것이 어떻게 달라지나, 켜 둔 게임에는 언제부터 들어가나(`Modules/Testing-Assets.md` 2-7).

**넣는 법** — 값만 바꾸면 바꿀 항목과 칸만 적은 표 파일을 `Logs/MomoiProject/`에 만들어 `표 가져오기 <종류> <파일>`로 넣는다(`Modules/Actions-Time.md` 10절). 컴파일하지 않고, 게임이 켜져 있어도 된다. 표로 표현되지 않는 칸(블록 안의 숫자)은 반영 스크립트의 `Staging.Work`로.

- [필수] 목록의 칸(`entries[0].weight` · `points[1].y`)은 그 항목의 표를 먼저 내보내 줄을 통째로 쓴다. 한 칸만 적으면 목록의 나머지 줄이 사라진다.
- 결과의 "새로 만듦"이 0이 아니면 ID를 잘못 적어 새 항목이 생긴 것이다.

## 2. 이상한 값을 찾을 때

- [필수] 값을 바꾸지 않는다. 틀린 것(게임이 잘못 돈다)과 물을 것(일부러 그랬을 수 있다)을 갈라 알리고, 무엇을 고칠지는 개발자가 정한다.
- `Logs/MomoiProject/DbStatus.txt`의 경고부터 본다. 게임을 켜 둔 동안에는 검사가 쉬므로 첫 줄의 시각을 확인한다.
- 같은 등급 · 단계끼리 견주고, 칸의 값만이 아니라 플레이어가 겪는 값으로도 견준다.
- 개발자가 괜찮다고 한 것은 다시 알리지 않는다(결정 기록 · 기준의 예외).

## 3. 기준을 정해 두기

개발자가 범위를 말하면("일반 몹은 세 대에서 다섯 대") 결정 기록에 적고, DB의 값으로 셈할 수 있으면 `Assets/MomoiProject/Code/Editor/BalanceRules.cs`에 검사를 둔다. 벗어난 항목은 통합 모니터의 DB와 `DbStatus.txt`에 경고로 나온다(빌드는 막지 않는다). [필수] 개발자가 말하지 않은 기준을 만들지 않는다.

```csharp
static class BalanceRules
{
    // D-41 일반 몹은 처음 무기로 3~5대. 예외: goldSlime — 도망가는 몹이라 한 대(개발자)
    [BalanceCheck("몹이 버티는 횟수")]
    static IEnumerable<(GameData item, string why)> MobHits(IReadOnlyList<GameData> all)
    {
        var damage = all.OfType<BalanceData>().First(b => b.Id == GameIds.Balance.StartDamage).value;
        foreach (var mob in all.OfType<MobData>().Where(m => !m.boss && m.Id != GameIds.Mob.GoldSlime))
        {
            var hits = Math.Ceiling(mob.maxHp / damage);
            if (hits < 3 || hits > 5) yield return (mob, $"처음 무기로 {hits}대입니다(기준 3~5대).");
        }
    }
}
```

한 항목의 칸만 보면 되는 기준은 그 종류의 `ValidateData`에 `context.Warning`으로 둔다(`Modules/DB-Editor.md` 7절).

## 4. 돌려서 재기

턴제는 `TestScenarios.Simulate`(`Modules/Testing-Assets.md` 5절), 실시간은 저절로 플레이하는 명령과 배속으로 잰다.

- [필수] 개발자가 켜 둔 판에서 돌리지 않는다. 그 판이 바뀐다.
- 앞뒤를 견줄 때는 같은 시드 묶음으로 돌리고, 몇 번 돌렸는지와 무엇을 들고 시작했는지를 함께 알린다. 100번이면 이기는 비율이 앞뒤 10%까지 어긋난다.
