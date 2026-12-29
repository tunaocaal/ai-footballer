# Soccer Arena

1v1 cube soccer in Unity, where two AI players learn to play against each other with [ML-Agents](https://github.com/Unity-Technologies/ml-agents) self-play.

![The arena](Scene.png)

## Status

The first network, `learning-1`, is ready. It trained for 20 million steps, and both players use it when you press Play.

![ELO rating of learning-1 during training, from 1,200 to 1,906](training/learning-1-elo.png)

## Play

1. Open the `soccer-arena` folder with Unity 6000.7.1f1.
2. Open `Assets/Scenes/Arena.unity` and press Play to watch the two networks play.

To play yourself, select `Player_Red` or `Player_Blue` in the scene and set `Behavior Type` to `Heuristic Only` in its `Behavior Parameters`.

| Player | Move | Shoot |
|---|---|---|
| **Red** | W A S D | Space |
| **Blue** | Arrow keys | Right Shift |

Hold the shoot key for a higher shot. Every round lasts 30 seconds or until a goal, and starts with the ball and the players in random places.

In the editor, a developer panel at the bottom left shows match data and changes the game speed. Press X to hide it and 1 to 7 to pick a speed.

## How the players learn

This is how `learning-1` works. Both players use the same network. It plays against itself and against its older versions.

- **Sees:** 19 numbers: the position and speed of both players and the ball, the way both players face, and how charged its own shot is.
- **Decides:** 10 times per second, where to move and whether to hold the shoot button, just like a person on the keyboard.
- **Reward:** +1 for a goal, -1 for conceding one, and a very small reward for moving the ball toward the opponent's goal.

## Versions

Each version gets less help than the one before and has to work out more by itself.

| Version | What the players see | Status |
|---|---|---|
| `learning-1` | Exact positions and speeds | Done, 20 million steps |
| `learning-2` | Positions only, they have to work out the speeds themselves | Planned |
| `learning-3` | Only what their rays hit, like looking around | Planned |

## Train

Training runs on Linux, with 256 fields at the same time. It needs Python 3.10 with `mlagents` 1.1.0.

1. In Unity, make a Linux build of the Arena scene as `build/linux/soccer.x86_64`.
2. Put `training/train.sh` and `training/learning-1.yaml` next to the `build` folder, together with a Python environment in `.venv`.
3. Run `bash train.sh learning-1`. Add `--resume` to continue after a stop.

## License

[MIT](LICENSE)
