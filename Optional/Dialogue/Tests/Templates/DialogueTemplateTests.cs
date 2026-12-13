// 대화 템플릿(Documentation~/AI/Templates/Dialogue)의 캐릭터 DB 종류는 컴파일되지 않는 글이라, 이 폴더에 같은 글(네임스페이스만 GBible.Dialogue.Tests)을 두어 테스트가 컴파일한다.
using System.IO;
using GBible.Data;
using NUnit.Framework;
using UnityEngine;

namespace GBible.Dialogue.Tests
{
    public sealed class DialogueTemplateTests
    {
        static string PackageRoot() =>
            UnityEditor.PackageManager.PackageInfo.FindForAssembly(typeof(GameData).Assembly)?.resolvedPath ?? Path.GetFullPath("Packages/com.momoi.gbible");

        static string Normalize(string text) => text.Replace("\r\n", "\n").TrimEnd();

        [Test]
        public void 캐릭터_템플릿과_테스트_사본이_같다()
        {
            var template = Path.Combine(PackageRoot(), "Documentation~", "AI", "Templates", "Dialogue", "CharacterData.cs.txt");
            var copy = Path.Combine(PackageRoot(), "Optional", "Dialogue", "Tests", "Templates", "CharacterData.cs");
            var expected = Normalize(File.ReadAllText(template)).Replace("namespace MomoiProject\n", "namespace GBible.Dialogue.Tests\n");
            Assert.AreEqual(expected, Normalize(File.ReadAllText(copy)), "템플릿을 고쳤으면 Tests/Templates/CharacterData.cs도 같게(네임스페이스만 GBible.Dialogue.Tests)");
        }

        [Test]
        public void 캐릭터_템플릿은_표정_그림과_키를_낸다()
        {
            var character = ScriptableObject.CreateInstance<CharacterData>();
            try
            {
                var smile = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 4, 4), Vector2.zero);
                character.expressions.Add(new CharacterExpression { id = "00" });
                character.expressions.Add(new CharacterExpression { id = "smile", sprite = smile });
                character.height = 160f;
                IStoryCharacter story = character;
                Assert.AreSame(smile, story.SpriteOf("smile"));
                Assert.IsNull(story.SpriteOf(""), "기본 표정(첫 표정 '00')은 그림이 없다");
                CollectionAssert.AreEqual(new[] { "00", "smile" }, story.ExpressionIds);
                Assert.AreEqual(160f, story.Height);
                Object.DestroyImmediate(smile);
            }
            finally
            {
                Object.DestroyImmediate(character);
            }
        }
    }
}
