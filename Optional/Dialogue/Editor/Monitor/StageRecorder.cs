// 연출 장면을 영상(mp4)으로 굽는다: 미리보기 무대(게임과 같은 무대)를 시간표대로 한 장씩 찍어 잇는다.
// 플레이어를 기다리는 곳(바리게이트)에서는 그 모습으로 잠깐 멈췄다가 넘어간다. 자막 = 그때의 대사 글(무대 카메라에 붙여 함께 찍는다).
// 요청 파일의 trecord가 부른다. 소리는 넣지 않는다.
using System;
using System.IO;
using UnityEditor.Media;
using UnityEngine;

namespace GBible.Dialogue
{
    static class StageRecorder
    {
        // height = 세로 픽셀(가로는 16:9), hold = 기다리는 곳마다 멈추는 시간(초). 돌려주는 글 = 결과(실패면 ✗로 시작).
        public static string Record(SceneGraphAsset scene, string path, int height = 720, int fps = 30, float hold = 0.7f)
        {
            if (scene == null) return "✗ 장면이 없습니다";
            var track = TweenTrack.Build(scene);
            height = Mathf.Clamp(height, 180, 2160) / 2 * 2;
            var width = Mathf.RoundToInt(height * 16f / 9f) / 2 * 2;
            var target = new RenderTexture(width, height, 24) { name = "영상 굽기", hideFlags = HideFlags.HideAndDontSave, antiAliasing = 4 };
            target.Create();
            var picture = new Texture2D(width, height, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave };
            var caption = new Caption();
            var frames = 0;
            // 차례: 대사가 바뀌는 때(영상의 초)와 그 글 — 영상 옆에 같은 이름의 .txt로 적는다.
            var chapters = new System.Text.StringBuilder();
            var shown = "";
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                var video = new VideoTrackAttributes { frameRate = new MediaRational(fps), width = (uint)width, height = (uint)height, includeAlpha = false, bitRateMode = UnityEditor.VideoBitrateMode.High };
                using (var encoder = new MediaEncoder(path, video))
                {
                    void Shoot(TweenFrame frame, string text)
                    {
                        if (!PreviewStage.Draw(frame, target, camera => caption.Place(camera, text))) throw new InvalidOperationException("미리보기 무대를 만들 수 없습니다");
                        var was = RenderTexture.active;
                        RenderTexture.active = target;
                        picture.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                        picture.Apply(false);
                        RenderTexture.active = was;
                        encoder.AddFrame(picture);
                        frames++;
                    }

                    // 기다린 시간의 합(게임의 시계와 같게 — 프레임마다 시계가 1/fps씩 흐른다).
                    var idle = 0f;
                    foreach (var segment in track.Segments)
                    {
                        var text = (segment.Trigger as LineNode)?.text ?? "";
                        if (text != shown && text.Length > 0) chapters.AppendLine($"{frames / (float)fps:0.0}\t{text}");
                        shown = text;
                        var steps = Mathf.CeilToInt(segment.Length * fps - 0.001f);
                        for (var i = 0; i < steps; i++)
                        {
                            var moving = track.Evaluate(Mathf.Min(segment.Start + i / (float)fps, segment.End), null, segment.Index);
                            moving.Clock += idle;
                            Shoot(moving, text);
                        }
                        if (!segment.Waits) continue;
                        // 기다리는 동안: 끝 모습 그대로, 시계만 흐른다(게임처럼 — 되풀이 모션 · 대상을 따라가는 카메라가 그 사이에도 움직인다).
                        var held = Mathf.Max(1, Mathf.RoundToInt(hold * fps));
                        for (var i = 0; i < held; i++)
                        {
                            var frame = track.Evaluate(segment.End, null, segment.Index);
                            frame.Clock += idle + (i + 1) / (float)fps;
                            Shoot(frame, text);
                        }
                        idle += held / (float)fps;
                    }
                }
            }
            catch (Exception error)
            {
                return "✗ 굽지 못함 — " + error.Message;
            }
            finally
            {
                caption.Dispose();
                PreviewStage.Release(target);
                target.Release();
                UnityEngine.Object.DestroyImmediate(target);
                UnityEngine.Object.DestroyImmediate(picture);
            }
            File.WriteAllText(Path.ChangeExtension(path, ".txt"), chapters.ToString());
            return $"{path} ({width}×{height} · {fps}fps · {frames}장 · {frames / (float)fps:0.0}초)";
        }

        // 자막: 무대 카메라 앞에 붙인 글(흰 글 + 검은 그림자). 확대(시야각)가 바뀌어도 화면에서 같은 크기 · 자리다.
        sealed class Caption : IDisposable
        {
            const float Distance = 1f;          // 무대의 '화면에 붙는 자리'와 같은 거리
            const float Tall = 0.042f;          // 글 높이(화면 높이 비율)
            const int FontSize = 64;
            GameObject _root;
            TextMesh _text, _shadow;
            Font _font;

            public void Place(Camera camera, string text)
            {
                if (_root == null)
                {
                    _font = Font.CreateDynamicFontFromOSFont(new[] { "Apple SD Gothic Neo", "AppleGothic", "Malgun Gothic", "Arial Unicode MS" }, FontSize);
                    _root = new GameObject("영상 자막") { hideFlags = HideFlags.HideAndDontSave };
                    _shadow = Line("그림자", Color.black, 5000);
                    _text = Line("글", Color.white, 5001);
                }
                if (_root.transform.parent != camera.transform) _root.transform.SetParent(camera.transform, false);
                var high = 2f * Distance * Mathf.Tan(camera.fieldOfView * 0.5f * Mathf.Deg2Rad);
                var wide = high * camera.aspect;
                var margin = high * 0.035f;
                _root.transform.localPosition = new Vector3(-wide * 0.5f + margin, -high * 0.5f + margin, Distance);
                _root.transform.localRotation = Quaternion.identity;
                _root.transform.localScale = Vector3.one;
                var size = high * Tall * 10f / FontSize;
                foreach (var line in new[] { _shadow, _text })
                {
                    if (line.text != text) line.text = text;
                    line.characterSize = size;
                }
                _shadow.transform.localPosition = new Vector3(high * 0.003f, -high * 0.003f, 0f);
            }

            TextMesh Line(string name, Color color, int order)
            {
                var holder = new GameObject(name) { hideFlags = HideFlags.HideAndDontSave };
                holder.transform.SetParent(_root.transform, false);
                var line = holder.AddComponent<TextMesh>();
                line.font = _font;
                line.fontSize = FontSize;
                line.anchor = TextAnchor.LowerLeft;
                line.color = color;
                var renderer = holder.GetComponent<MeshRenderer>();
                renderer.sharedMaterial = _font.material;
                renderer.sortingOrder = order;
                return line;
            }

            public void Dispose()
            {
                if (_root != null) UnityEngine.Object.DestroyImmediate(_root);
                _root = null;
            }
        }
    }
}
