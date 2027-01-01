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
| `learning-3` | Only what is in front of them, in a 90 degree view | Done, 20 million steps |

## Status

![ELO ratings during training, all starting at 1,200: learning-1 rises to 1,906, learning-2 to 2,019 and learning-3 to 1,789](training/elo.png)

Each network earned its ELO only against its own older versions, so the ratings in the chart can't be compared. That is why `learning-2` has the highest ELO but still lost to `learning-1`.

### Matches between the versions

How often each version won, out of 1,000 matches per pair:

| | against `learning-1` | against `learning-2` | against `learning-3` |
|---|:---:|:---:|:---:|
| `learning-1` won | – | **58.4%** | **70.9%** |
| `learning-2` won | 37.4% | – | **66.6%** |
| `learning-3` won | 27.2% | 29.3% | – |

## How the players learn

Both players use the same network. It plays against itself and against its older versions.

- `learning-1` knows where the ball and both players are, which way the players face and how fast everything moves.
- `learning-2` knows the same, but not the speeds. It works them out from the last 3 moments.
- `learning-3` only sees the ball and the opponent while they are in its 90 degree view. It also sees how far the walls are and which way it faces, but nobody tells it where it stands. It remembers the last 3 moments too.

All of them also know how charged their own shot is. They decide where to move and when to shoot 10 times per second, and get the same rewards:

| What happens | Reward |
|---|---|
| Scores a goal | +1 |
| Concedes a goal | -1 |
| The ball moves 1 meter toward the opponent's goal | +0.01 |
| The ball moves 1 meter toward its own goal | -0.01 |

## Play

1. Open the `soccer-arena` folder with Unity 6000.7.1f1.
2. Open `Assets/Scenes/Arena.unity` and press Play to watch the two networks play.

To play yourself, select `Player_Red` or `Player_Blue` in the scene and set `Behavior Type` to `Heuristic Only` in its `Behavior Parameters`.

| Player | Move | Shoot |
|---|---|---|
| **Red** | W A S D | Space |
| **Blue** | Arrow keys | Right Shift |

Hold the shoot key for a higher shot. Every round lasts 30 seconds or until a goal, and starts with the ball and the players in random places.

In the editor, a developer panel at the top left picks which version plays as red and as blue, colors what `learning-3` sees and changes the game speed. Press X to hide it, V to turn the colors on or off and 1 to 7 to pick a speed.

## Train

Training runs on Linux, with 256 fields at the same time. It needs Python 3.10 with `mlagents` 1.1.0.

1. In Unity, make a Linux build of the Arena scene as `build/linux/soccer.x86_64`.
2. Put `training/train.sh` and `training/learning-3.yaml` next to the `build` folder, together with a Python environment in `.venv`.
3. Run `bash train.sh learning-3`. Add `--resume` to continue after a stop.

## License

[MIT](LICENSE)
