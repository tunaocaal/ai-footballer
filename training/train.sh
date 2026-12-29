#!/bin/bash
# Trains a network on the Linux PC. Run it from ~/soccer-arena:
#   bash train.sh learning-1            start
#   bash train.sh learning-1 --resume   continue after a stop
# Needs learning-1.yaml, the Linux build in build/linux and the Python environment in .venv
name=$1
shift

# This network is small, so the processor trains it faster than the graphics card
export CUDA_VISIBLE_DEVICES=""

.venv/bin/mlagents-learn "$name.yaml" --run-id="$name" \
    --env=build/linux/soccer.x86_64 --no-graphics \
    --num-envs=4 --num-areas=64 --time-scale=20 "$@"
