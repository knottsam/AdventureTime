#!/usr/bin/env bash
# Runs the game's test scripts several at a time and prints one summary.
#
#   tools/run-tests.sh                 build, then run every script
#   tools/run-tests.sh play menus      build, then run just these
#   tools/run-tests.sh -j 4            run at most 4 at once (default 8)
#   tools/run-tests.sh --no-build      use the last build as it is
#   tools/run-tests.sh --silent        real audio at zero volume instead of --mute
#
# It builds into $TEMP/pip-build, so it works while the game is running. Each script writes its
# screenshots and save to $TEMP/pip-tests/<name> and its output to $TEMP/pip-tests/<name>.txt.
# The script names come from the list in TestScripts.cs. The slowest scripts (by their last run's
# time, kept in $TEMP/pip-tests/timings.txt) start first, so the run finishes sooner.
# Exits with 1 if any script failed.
set -u
cd "$(dirname "$0")/.."

jobs=8; build=1; audio=--mute; names=()
while [ $# -gt 0 ]; do
    case "$1" in
        -j) jobs="$2"; shift 2 ;;
        --no-build) build=0; shift ;;
        --silent) audio=--silent; shift ;;
        -h|--help) sed -n '2,14p' "$0" | sed 's/^# \{0,1\}//'; exit 0 ;;
        *) names+=("$1"); shift ;;
    esac
done

bin="$TEMP/pip-build"
out="$TEMP/pip-tests"
mkdir -p "$out"

if [ "$build" = 1 ]; then
    echo "Building..."
    if ! dotnet build src/PipGame -c Release -o "$bin" > "$out/build.txt" 2>&1; then
        grep -E " error " "$out/build.txt" | sort -u
        echo "Build failed: see $out/build.txt"
        exit 1
    fi
fi

# every script in TestScripts.Get, plus smoke (the default case)
all=$(tr -d '\r' < src/PipGame/Testing/TestScripts.cs | grep -oE '^ +"[a-z0-9]+" =>' | grep -oE '[a-z0-9]+')
all="smoke $(echo $all | tr '\n' ' ')"
if [ ${#names[@]} -eq 0 ]; then names=($all); fi
for n in "${names[@]}"; do
    if ! echo " $all " | grep -q " $n "; then echo "No such script: $n (scripts: $all)"; exit 1; fi
done

# slowest first, by the last recorded times; scripts never timed go first of all
timings="$out/timings.txt"
touch "$timings"
order=$(for n in "${names[@]}"; do
    t=$(grep -E "^$n " "$timings" | tail -1 | cut -d' ' -f2)
    echo "${t:-99999} $n"
done | sort -rn | cut -d' ' -f2)

run_one() {
    local n="$1" start end code fails
    start=$(date +%s)
    dotnet "$bin/PipAndTheSunkenRuin.dll" --test "$n" --out "$out/$n" "$audio" > "$out/$n.txt" 2>&1
    code=$?
    end=$(date +%s)
    fails=$(grep -c 'FAIL:' "$out/$n.txt")
    # an exit code of 0 with no failures is a pass; anything else (a crash too) is a failure
    if [ "$code" = 0 ] && [ "$fails" = 0 ]; then echo "$n pass $((end - start)) 0"; else echo "$n FAIL $((end - start)) $fails"; fi
}
export -f run_one
export bin out audio

echo "Running ${#names[@]} scripts, $jobs at a time..."
exec 3>&1 # progress lines go straight to the screen
t0=$(date +%s)
results=$(echo "$order" | xargs -P "$jobs" -I{} bash -c 'r=$(run_one {}); echo "$r" >&2; echo "$r"' 2> >(while read -r n r s f; do printf '  %-11s %-4s %4ss\n' "$n" "$r" "$s" >&3; done))
t1=$(date +%s)
sleep 0.2 # let the progress lines finish printing

# keep this run's times for ordering the next one
{ grep -vE "^($(echo "$results" | cut -d' ' -f1 | paste -sd'|')) " "$timings"; echo "$results" | awk '{print $1, $3}'; } > "$timings.new" && mv "$timings.new" "$timings"

failed=$(echo "$results" | awk '$2 == "FAIL"' | cut -d' ' -f1)
echo
echo "$(echo "$results" | grep -c ' pass ') of ${#names[@]} passed in $((t1 - t0))s"
for n in $failed; do
    echo
    echo "FAILED: $n (log: $out/$n.txt)"
    # the first failures, or if there are none (a crash, say) the end of the log
    { grep -E 'FAIL:|Unhandled exception' "$out/$n.txt" || tail -3 "$out/$n.txt"; } | head -5 | sed 's/^/  /'
done
[ -z "$failed" ]
