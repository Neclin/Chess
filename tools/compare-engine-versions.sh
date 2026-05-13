#!/usr/bin/env bash
set -euo pipefail

GAMES=${GAMES:-50}
TIME_MS=${TIME_MS:-100}

REPO_ROOT="$(cd "$(dirname "$0")/.." && pwd)"
BOOK_PATH="$REPO_ROOT/Assets/Resources/openings.bytes"
RUN_TIMESTAMP="$(date +%Y%m%d-%H%M%S)"
OUTPUT_ROOT="$REPO_ROOT/docs/data/selfplay/feature-progression-$RUN_TIMESTAMP"

if [ ! -f "$BOOK_PATH" ]; then
    echo "ERROR: opening book not found at $BOOK_PATH" >&2
    exit 1
fi

PROGRESSION_CHAIN=(baseline tt tt_ordering full_no_qsearch full)

mkdir -p "$OUTPUT_ROOT"

dotnet build "$REPO_ROOT/tools/selfplay" \
    --configuration Release \
    --nologo --verbosity quiet

for chainStageIndex in $(seq 0 $((${#PROGRESSION_CHAIN[@]} - 2))); do
    earlierConfig="${PROGRESSION_CHAIN[$chainStageIndex]}"
    laterConfig="${PROGRESSION_CHAIN[$((chainStageIndex + 1))]}"

    echo ""
    echo "================================================================"
    echo "$earlierConfig vs $laterConfig"
    echo "================================================================"

    dotnet run --project "$REPO_ROOT/tools/selfplay" --configuration Release -- \
        pair "$earlierConfig" "$laterConfig" \
        --games "$GAMES" --time-ms "$TIME_MS" \
        --book "$BOOK_PATH" \
        --out "$OUTPUT_ROOT/$earlierConfig-vs-$laterConfig"
done

echo ""
echo "================================================================"
echo "Summary: feature progression chain"
echo "  $GAMES games, $TIME_MS ms/move"
echo "  Output: $OUTPUT_ROOT"
echo "================================================================"
for chainStageIndex in $(seq 0 $((${#PROGRESSION_CHAIN[@]} - 2))); do
    earlierConfig="${PROGRESSION_CHAIN[$chainStageIndex]}"
    laterConfig="${PROGRESSION_CHAIN[$((chainStageIndex + 1))]}"
    pairingDirectory="$OUTPUT_ROOT/$earlierConfig-vs-$laterConfig"

    echo ""
    echo "$earlierConfig vs $laterConfig:"
    if [ -f "$pairingDirectory/selfplay-summary.csv" ]; then
        cat "$pairingDirectory/selfplay-summary.csv"
    else
        echo "  (no summary CSV produced)"
    fi
done
