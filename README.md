# AI Footballer

Teaching an AI to play football like a real player, one version at a time.

Two cube players learn by playing against each other in Unity, with [ML-Agents](https://github.com/Unity-Technologies/ml-agents) self-play. Nobody shows them how to play. The goal is a player that can adapt to any field, even one it has never seen, with other sizes and obstacles.

![Two learning-2 players playing against each other](Gameplay.gif)

## Versions

Each version gets less help than the one before and has to work out more by itself.

| Version | What the players see | Status |
|---|---|---|
| `learning-1` | Exact positions and speeds | Done, 20 million steps |
| `learning-2` | Positions only, they have to work out the speeds themselves | Done, 20 million steps |
| `learning-3` | Only what is in front of them, in a 90 degree view | Training |

## Status

`learning-1` and `learning-2` are ready. Each trained from zero for 20 million steps. When you press Play, both players use the newest one, `learning-2`. To watch `learning-1`, check out the `learning-1` tag.

![ELO ratings during training: learning-1 rises from 1,200 to 1,906 and learning-2 to 2,019](training/elo.png)

### learning-1 against learning-2

They played 1,000 matches of one round each. Both networks played half of them as red and half as blue. Seeing the speeds is still an advantage, but `learning-2` holds up well without them.

| | Matches won |
|---|---|
| `learning-1` | 58.4% |
| `learning-2` | 37.4% |
| Draws | 4.2% |

`learning-2` has the higher ELO in the chart above, but still lost. Each network earned its ELO only against its own older versions, so the two ratings can't be compared.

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

Both players use the same network. It plays against itself and against its older versions.

- **Sees:** the position of both players and the ball, the way both players face, and how charged its own shot is. `learning-1` is also told all the speeds. `learning-2` sees the last 3 moments instead, 0.1 seconds apart.
- **Decides:** 10 times per second, where to move and whether to hold the shoot button, just like a person on the keyboard.
- **Reward:** +1 for a goal, -1 for conceding one, and a very small reward for moving the ball toward the opponent's goal.

## Train

Training runs on Linux, with 256 fields at the same time. It needs Python 3.10 with `mlagents` 1.1.0.

1. In Unity, make a Linux build of the Arena scene as `build/linux/soccer.x86_64`.
2. Put `training/train.sh` and `training/learning-2.yaml` next to the `build` folder, together with a Python environment in `.venv`.
3. Run `bash train.sh learning-2`. Add `--resume` to continue after a stop.

## License

[MIT](LICENSE)
