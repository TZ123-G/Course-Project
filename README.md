# Course Project

Unity digital-human course demo based on the imported Yaoguang FBX model.

## What is included

- Local lip sync without Salsa: generated/offline audio, microphone input, and external AudioSource support.
- Facial expression system using the model's BlendShapes.
- Voice command actions on Windows through `KeywordRecognizer`, with keyboard/UI fallback.
- Convai bridge that keeps custom voice fields and binds Convai response audio back into local lip sync.

## How to run

1. Open the project with Unity `2022.3.62f3c1`.
2. Open `Assets/Scenes/CourseDesignScene.unity`.
3. Press Play.

You can also rebuild the demo scene from `Tools/Course Design/Build Demo Scene`.

## Demo controls

- UI buttons in the scene trigger offline voice, microphone lip sync, expressions, and actions.
- Keyboard fallback: `1` happy, `2` angry, `3` sad, `4` surprised, `5` shy, `W` wave, `N` nod, `B` bow, `S` stop, `V` toggle full-body and full-screen face close-up views.
- Chinese speech commands on Windows include happy, angry, sad, surprised, shy, wave, nod, bow, and stop phrases.

## Game view quality

- In the Unity Game view, set Scale to `1x`.
- Use a Game view resolution such as `1920x1080` or higher. A low-resolution Game view enlarged by the Scale slider will look blocky even when the Scene view looks sharp.
- The scene includes `CourseRenderQualityBootstrap`, which forces Ultra quality, 8x MSAA, full-resolution textures, anisotropic filtering, and disables dynamic camera resolution at Play time.
- The face inset is a small viewport, so zooming a screenshot of that inset cannot be as sharp as a full-resolution Scene view. Use `V` or the `Toggle View` button for full-screen face close-up rendering.

## Convai custom voice

Configure the character voice in Convai Playground. If using a custom ElevenLabs voice, keep the voice ID in the `ConvaiVoiceBridge` component; do not commit API keys or private voice credentials to the project.
