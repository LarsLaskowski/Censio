#!/usr/bin/env bash
# Tests release-check.sh the way the acceptance criteria AC2 to AC8 of feature 5, AC1 to AC4 of issue #78 and AC1 to AC3
# and AC5 of feature 44 (the commands zip-digest and notes, record 0120) describe: every case asserts the
# exit code and the exact annotation line (the last line of the output). Run from the repository root; needs docker
# with buildx and a running daemon, curl, git, dotnet, python3, zip and unzip. It builds the Companion and the
# server image once with version 1.2.3, starts a local registry (registry:2 pinned by digest) on 127.0.0.1 and
# pushes only there. Pushes nothing to Docker Hub and logs in nowhere.
# The ZIP built with version 1.2.3 is copied to ${RUNNER_TEMP:-${TMPDIR:-/tmp}}/companion-dry-run for the CI artifact.
# Every failure prints "release-check-test: <case>: <expected> / <actual>".
set -euo pipefail

script="$(pwd)/.github/scripts/release-check.sh"
registry_image="registry@sha256:a3d8aaa63ed8681a604f1dea0aa03f100d5895b6a58ace528858a7b332415373"
version="1.2.3"
other_version="1.2.4"
zero_digest="sha256:0000000000000000000000000000000000000000000000000000000000000000"
work="$(mktemp -d)"
dry_run_dir="${RUNNER_TEMP:-${TMPDIR:-/tmp}}/companion-dry-run"
registry_name="release-check-test-registry-$$"
images=()
skipped=()
out=""
rc=0

cleanup()
{
    local name

    docker rm -f "$registry_name" > /dev/null 2>&1 || true
    for name in "${images[@]}"; do
        docker image rm -f "$name" > /dev/null 2>&1 || true
    done
    rm -rf "$work"
}
trap cleanup EXIT

step()
{
    echo "== $1"
}

fail()
{
    local case_name="$1"
    local expected="$2"
    local actual="$3"

    echo "release-check-test: ${case_name}: ${expected} / ${actual}" >&2
    exit 1
}

# Runs a command, keeps its combined output in "out" and its exit code in "rc".
run()
{
    rc=0
    out="$("$@" 2>&1)" || rc=$?
}

last_line()
{
    printf '%s' "${out##*$'\n'}"
}

expect_equal()
{
    local case_name="$1"
    local expected="$2"
    local actual="$3"

    if [[ "$expected" != "$actual" ]]; then
        fail "$case_name" "$expected" "$actual"
    fi
}

# Runs the script and expects exit code 1 with the given text as the annotation on the last line.
expect_error()
{
    local case_name="$1"
    local text="$2"
    shift 2

    run bash "$script" "$@"
    if ((rc != 0)) && ((rc != 1)); then
        echo "$out" >&2
    fi
    expect_equal "${case_name} exit code" "1" "$rc"
    expect_equal "${case_name} annotation" "::error::${text}" "$(last_line)"
}

# Runs the script and expects exit code 0 and exactly the given output.
expect_ok()
{
    local case_name="$1"
    local expected="$2"
    shift 2

    run bash "$script" "$@"
    if ((rc != 0)); then
        echo "$out" >&2
    fi
    expect_equal "${case_name} exit code" "0" "$rc"
    expect_equal "${case_name} output" "$expected" "$out"
}

tag_error()
{
    local tag="$1"

    printf "Release tag '%s' is not of the form vMAJOR.MINOR.PATCH." "$tag"
}

form_error()
{
    local value="$1"

    printf 'The value %s passed from an earlier job is not of the expected form.' "$value"
}

image_id_of()
{
    local image="$1"

    docker image inspect --format '{{.Id}}' "$image"
}

registry_digest()
{
    local reference="$1"

    docker buildx imagetools inspect "$reference" --format '{{.Manifest.Digest}}'
}

# Builds an image of one file without network access; further arguments are extra build options.
build_tiny()
{
    local name="$1"
    local directory="${work}/tiny-${RANDOM}"

    mkdir -p "$directory"
    printf 'tiny' > "${directory}/f"
    printf 'FROM scratch\nCOPY f /f\n' > "${directory}/Dockerfile"
    images+=("$name")
    shift
    docker build -q "$@" -t "$name" "$directory" > /dev/null
}

step "AC4: tag"
expect_ok "AC4 v0.1.0" "0.1.0" tag v0.1.0
expect_ok "AC4 v10.20.30" "10.20.30" tag v10.20.30
for bad in v1.2 v1.2.3-rc.1 1.2.3 v01.2.3 V1.2.3 v1.2.3.4 "" 'v1.2.3;id' 'v1.2.3"'; do
    expect_error "AC4 '${bad}'" "$(tag_error "$bad")" tag "$bad"
done
mkdir "${work}/inject"
(
    cd "${work}/inject"
    injected=$'v1.2.3$(touch pwned)'
    run bash "$script" tag "$injected"
    expect_equal "AC4 injection exit code" "1" "$rc"
    expect_equal "AC4 injection annotation" "::error::$(tag_error "$injected")" "$(last_line)"
    if [[ -e pwned ]]; then
        fail "AC4 injection" "no file pwned" "pwned exists"
    fi
)
expect_error "AC4 percent" "$(tag_error 'v1.2.3%250A')" tag 'v1.2.3%0A'
expect_error "AC4 line break" "Release tag 'v1.2.3%0Ax' is not of the form vMAJOR.MINOR.PATCH." tag $'v1.2.3\nx'
expect_error "AC4 trailing line break" "Release tag 'v1.2.3%0A' is not of the form vMAJOR.MINOR.PATCH." tag $'v1.2.3\n'
expect_error "AC4 carriage return" "Release tag 'v1.2.3%0D' is not of the form vMAJOR.MINOR.PATCH." tag $'v1.2.3\r'

step "AC4: form"
digest="sha256:$(printf 'a%.0s' {1..64})"
expect_ok "AC4 form version" "" form version version 1.2.3
expect_ok "AC4 form digest" "" form digest digest "$digest"
for bad in v1.2.3 '1.2.3;id' 1.2 "" $'1.2.3\n'; do
    expect_error "AC4 form version '${bad}'" "$(form_error version)" form version version "$bad"
done
for bad in "sha256:$(printf 'A%.0s' {1..64})" "sha256:$(printf 'a%.0s' {1..63})" "${digest}"$'\n' "${digest};id" "" "$(printf 'a%.0s' {1..64})"; do
    expect_error "AC4 form digest '${bad}'" "$(form_error image-id)" form digest image-id "$bad"
done

# Feature 44 (record 0120): the commands zip-digest and notes read files only, so these cases need neither Docker nor a build.
# mkjson <file> <asset-name> <digest> <body-file>: a release JSON; <digest> is a value, or null, empty or missing;
# <body-file> is a file whose bytes are the body, or null.
mkjson()
{
    python3 -I - "$@" << 'PY'
import json
import sys

path, name, digest, body_path = sys.argv[1:5]
asset = {"name": name, "size": 1}
if digest == "null":
    asset["digest"] = None
elif digest == "empty":
    asset["digest"] = ""
elif digest != "missing":
    asset["digest"] = digest
body = None
if body_path != "null":
    with open(body_path, "rb") as handle:
        body = handle.read().decode("utf-8")
release = {"tag_name": "v1.2.3", "assets": [{"name": "other.txt", "digest": "sha256:" + "0" * 64}, asset], "body": body}
with open(path, "w", encoding="utf-8") as handle:
    json.dump(release, handle)
PY
}

# Prints the expected block (the layout of the plan) with the line end given as the first argument.
expected_block()
{
    local eol="$1"
    local zip_hex="$2"
    local image_digest="$3"
    local guide="https://github.com/owner/repo/blob/v${version}/docs/USER_GUIDE.md"

    printf '%s%s' '<!-- censio-release:begin -->' "$eol"
    printf '%s%s' '## Downloads and upgrading' "$eol"
    printf '%s' "$eol"
    printf '%s%s' "- Companion: \`Censio-${version}-win-x64.zip\`, SHA-256 \`${zip_hex}\`" "$eol"
    printf '%s%s' "- Server image: \`networlddev/censio:${version}\`, digest \`${image_digest}\`" "$eol"
    printf '%s' "$eol"
    printf '%s%s' '```text' "$eol"
    printf '%s%s' "docker pull networlddev/censio@${image_digest}" "$eol"
    printf '%s%s' '```' "$eol"
    printf '%s' "$eol"
    printf '%s%s' '### Upgrading' "$eol"
    printf '%s' "$eol"
    printf '%s%s' '- Update the Companion and the server to this release together.' "$eol"
    printf '%s%s' '- Going back to an older image on the same volume is not supported.' "$eol"
    printf '%s%s' "- What to do from your version: [Recreate and update](${guide}#recreate-and-update) ([Deutsch](${guide}#neu-erstellen-und-aktualisieren))" "$eol"
    printf '%s%s' '<!-- censio-release:end -->' "$eol"
}

step "AC1/AC2: zip-digest"
zip_name="Censio-${version}-win-x64.zip"
zip_file="${work}/${zip_name}"
printf 'zip content' > "$zip_file"
zip_hex="$(sha256sum "$zip_file" | cut -d ' ' -f 1)"
zip_sum="sha256:${zip_hex}"
image_sum="sha256:$(printf 'b%.0s' {1..64})"
release_json="${work}/release.json"
mkjson "$release_json" "$zip_name" "$zip_sum" null
expect_ok "AC1 zip-digest match" "$zip_sum" zip-digest "$release_json" "$zip_file"
mkjson "$release_json" "Censio-9.9.9-win-x64.zip" "$zip_sum" null
expect_error "AC2 no asset" "The release has no asset ${zip_name}." zip-digest "$release_json" "$zip_file"
for mode in null empty missing; do
    mkjson "$release_json" "$zip_name" "$mode" null
    expect_error "AC2 no digest ${mode}" "GitHub records no digest for ${zip_name}." zip-digest "$release_json" "$zip_file"
done
for bad in "sha256:${zip_hex^^}" "md5:abc" "sha256:${zip_hex:1}" "${zip_sum}"$'\n'; do
    mkjson "$release_json" "$zip_name" "$bad" null
    expect_error "AC2 digest form '${bad}'" "GitHub's digest of ${zip_name} is not of the expected form." zip-digest "$release_json" "$zip_file"
done
mkjson "$release_json" "$zip_name" "$zero_digest" null
expect_error "AC2 mismatch" "${zip_name} has SHA-256 ${zip_sum}, but GitHub records ${zero_digest}." zip-digest "$release_json" "$zip_file"
printf 'not json' > "${work}/broken.json"
expect_error "AC2 unreadable json" "The release JSON could not be read." zip-digest "${work}/broken.json" "$zip_file"
expect_error "AC2 missing json" "The release JSON could not be read." zip-digest "${work}/absent.json" "$zip_file"
printf '[]' > "${work}/list.json"
expect_error "AC2 json without assets" "The release JSON could not be read." zip-digest "${work}/list.json" "$zip_file"

step "AC1/AC2/AC3/AC5: notes"
notes_out="${work}/notes-out.md"
notes_expected="${work}/notes-expected.md"
broken_text="The release text holds a broken Censio block: keep one pair of the lines <!-- censio-release:begin --> and <!-- censio-release:end -->, or none."

# Runs notes on the release JSON made from a body file (or null) with the asset digest of the ZIP.
run_notes()
{
    local body_file="$1"

    rm -f "$notes_out"
    mkjson "$release_json" "$zip_name" "$zip_sum" "$body_file"
    run bash "$script" notes "$release_json" owner/repo networlddev/censio "$version" "$zip_sum" "$image_sum" "$notes_out"
}

expect_notes()
{
    local case_name="$1"

    expect_equal "${case_name} exit code" "0" "$rc"
    if ! cmp -s "$notes_expected" "$notes_out"; then
        fail "${case_name} file" "$(od -c "$notes_expected" | head -n 20)" "$(od -c "$notes_out" 2> /dev/null | head -n 20)"
    fi
}

expect_notes_error()
{
    local case_name="$1"
    local text="$2"

    expect_equal "${case_name} exit code" "1" "$rc"
    expect_equal "${case_name} annotation" "::error::${text}" "$(last_line)"
    if [[ -e "$notes_out" ]]; then
        fail "${case_name} out-file" "absent" "present"
    fi
}

expected_block $'\n' "$zip_hex" "$image_sum" > "${work}/block-lf.md"
expected_block $'\r\n' "$zip_hex" "$image_sum" > "${work}/block-crlf.md"
old_block="${work}/block-old.md"
expected_block $'\n' "$(printf 'c%.0s' {1..64})" "sha256:$(printf 'd%.0s' {1..64})" > "$old_block"

# A null, an empty and a blank body: the block only.
cp "${work}/block-lf.md" "$notes_expected"
run_notes null
expect_notes "AC1 notes null body"
: > "${work}/body.md"
run_notes "${work}/body.md"
expect_notes "AC1 notes empty body"
printf '  \n\n' > "${work}/body.md"
run_notes "${work}/body.md"
expect_notes "AC1 notes blank body"

# The upgrading lines of AC5 are those of the expected block (version, link at the tag, both languages).
for anchor in "#recreate-and-update" "#neu-erstellen-und-aktualisieren"; do
    if ! grep -qF "/blob/v${version}/docs/USER_GUIDE.md${anchor}" "${work}/block-lf.md"; then
        fail "AC5 upgrading link ${anchor}" "a link at the tag" "none"
    fi
done

# Administrator text before the block: kept, one empty line, the block.
printf '## What changed\n\n- a thing\n' > "${work}/body.md"
{
    printf '## What changed\n\n- a thing\n\n'
    cat "${work}/block-lf.md"
} > "$notes_expected"
run_notes "${work}/body.md"
expect_notes "AC1 notes admin text"

# CRLF text: the line ends of the text are kept, the block gets CRLF.
printf '## What changed\r\n\r\n- a thing\r\n' > "${work}/body.md"
{
    printf '## What changed\r\n\r\n- a thing\r\n\r\n'
    cat "${work}/block-crlf.md"
} > "$notes_expected"
run_notes "${work}/body.md"
expect_notes "AC1 notes CRLF"

# A heading of the block's name outside the marks is the administrator's text.
printf '## Downloads and upgrading\n\nmine\n' > "${work}/body.md"
{
    printf '## Downloads and upgrading\n\nmine\n\n'
    cat "${work}/block-lf.md"
} > "$notes_expected"
run_notes "${work}/body.md"
expect_notes "AC1 notes same heading"

# A re-run (AC3): an old block with other values in the middle and text after it. One block at the end, the text stays.
{
    printf 'before\n\n'
    cat "$old_block"
    printf '\nadded later\n'
} > "${work}/body.md"
{
    printf 'before\n\n\nadded later\n\n'
    cat "${work}/block-lf.md"
} > "$notes_expected"
run_notes "${work}/body.md"
expect_notes "AC3 notes replace"
expect_equal "AC3 one block" "1" "$(grep -c 'censio-release:begin' "$notes_out")"

# A block alone is replaced, and a second run over the result changes nothing.
cp "$old_block" "${work}/body.md"
cp "${work}/block-lf.md" "$notes_expected"
run_notes "${work}/body.md"
expect_notes "AC3 notes only block"
cp "$notes_out" "${work}/body.md"
run_notes "${work}/body.md"
expect_notes "AC3 notes idempotent"

# Broken blocks.
broken_cases=(
    $'text\n<!-- censio-release:begin -->\nx\n'
    $'text\n<!-- censio-release:end -->\n'
    $'<!-- censio-release:begin -->\n<!-- censio-release:end -->\n<!-- censio-release:begin -->\n<!-- censio-release:end -->\n'
    $'<!-- censio-release:end -->\n<!-- censio-release:begin -->\n'
    $'<!-- censio-release:begin --> \nx\n<!-- censio-release:end -->\n'
    $'> <!-- censio-release:begin -->\nx\n<!-- censio-release:end -->\n'
    $'<!-- Censio-Release:begin -->\nx\n<!-- censio-release:end -->\n'
)
broken_names=("begin only" "end only" "two blocks" "end before begin" "mark with trailing space" "mark in a blockquote" "mark in other case")
for index in "${!broken_cases[@]}"; do
    printf '%s' "${broken_cases[index]}" > "${work}/body.md"
    run_notes "${work}/body.md"
    expect_notes_error "AC2 broken block (${broken_names[index]})" "$broken_text"
done

# A value that is not of the expected form. The position is that of the argument after "notes <json>".
printf 'x' > "${work}/body.md"
mkjson "$release_json" "$zip_name" "$zip_sum" "${work}/body.md"
notes_form()
{
    local label="$1"
    local value="$2"
    local position="$3"
    local arguments=(owner/repo networlddev/censio "$version" "$zip_sum" "$image_sum")

    arguments["$position"]="$value"
    rm -f "$notes_out"
    run bash "$script" notes "$release_json" "${arguments[@]}" "$notes_out"
    expect_notes_error "AC2 notes form ${label} '${value}'" "$(form_error "$label")"
}
for bad in "1.2" $'1.2.3\n' $'1.\n2.3' ""; do
    notes_form version "$bad" 2
done
for bad in "owner" "owner/repo/x" $'owner/re\npo' $'owner/repo\n' "own er/repo" ""; do
    notes_form repository "$bad" 0
done
for bad in "networlddev" $'networlddev/censio\n' "net/cen sio"; do
    notes_form image-repository "$bad" 1
done
for bad in "sha256:abc" "${zip_sum}"$'\n' "${zip_sum^^}" $'sha256:aa\naa' ""; do
    notes_form zip-digest "$bad" 3
done
for bad in "sha256:abc" "${image_sum}"$'\n' "${image_sum^^}" $'sha256:aa\naa' ""; do
    notes_form digest "$bad" 4
done

# The asset's digest changed since the ZIP was checked, or is gone; the JSON is unreadable.
mkjson "$release_json" "$zip_name" "$zero_digest" "${work}/body.md"
rm -f "$notes_out"
run bash "$script" notes "$release_json" owner/repo networlddev/censio "$version" "$zip_sum" "$image_sum" "$notes_out"
expect_notes_error "AC2 notes asset changed" "GitHub records ${zero_digest} for ${zip_name}, expected ${zip_sum}."
mkjson "$release_json" "$zip_name" null "${work}/body.md"
rm -f "$notes_out"
run bash "$script" notes "$release_json" owner/repo networlddev/censio "$version" "$zip_sum" "$image_sum" "$notes_out"
expect_notes_error "AC2 notes no digest" "GitHub records no digest for ${zip_name}."
rm -f "$notes_out"
run bash "$script" notes "${work}/broken.json" owner/repo networlddev/censio "$version" "$zip_sum" "$image_sum" "$notes_out"
expect_notes_error "AC2 notes unreadable json" "The release JSON could not be read."

step "AC5: on-main"
repo="${work}/repo"
git init -q -b main "$repo"
git -C "$repo" config user.name test
git -C "$repo" config user.email test@example.com
git -C "$repo" config commit.gpgsign false
git -C "$repo" config tag.gpgsign false
git -C "$repo" commit -q --allow-empty -m first
git -C "$repo" tag v1.0.0
git -C "$repo" commit -q --allow-empty -m second
git -C "$repo" tag v1.0.1
git -C "$repo" switch -q -c side
git -C "$repo" commit -q --allow-empty -m side
git -C "$repo" tag v1.0.2
side_sha="$(git -C "$repo" rev-parse HEAD)"
git -C "$repo" switch -q main
(
    cd "$repo"
    expect_ok "AC5 older commit" "" on-main v1.0.0 main
    expect_ok "AC5 head of main" "" on-main v1.0.1 main
    expect_error "AC5 side branch" "Release tag 'v1.0.2' points to commit ${side_sha}, which is not on main." on-main v1.0.2 main
)

step "AC6: prerelease"
expect_ok "AC6 pre-release" "" prerelease v1.2.3 true
run bash "$script" prerelease v1.2.3 false
expect_equal "AC6 full release exit code" "0" "$rc"
expect_equal "AC6 full release warning" "::warning::Release v1.2.3 was published as a full release; publish releases as pre-releases so they are not shown as the latest release before their artifacts exist." "$out"

step "AC7: dockerhub-secrets"
expect_ok "AC7 both set" "" dockerhub-secrets true true
for pair in "false true" "true false" "false false"; do
    # shellcheck disable=SC2086 # the two words are the two arguments
    expect_error "AC7 ${pair}" "Docker Hub credentials are missing: set DOCKERHUB_USERNAME and DOCKERHUB_TOKEN as secrets of the environment release." dockerhub-secrets $pair
done

step "Issue 78: newest"
newest_repo="${work}/newest"
git init -q -b main "$newest_repo"
git -C "$newest_repo" config user.name test
git -C "$newest_repo" config user.email test@example.com
git -C "$newest_repo" config commit.gpgsign false
git -C "$newest_repo" config tag.gpgsign false
git -C "$newest_repo" commit -q --allow-empty -m first
git -C "$newest_repo" tag v1.0.0
(
    cd "$newest_repo"
    expect_ok "I78-AC1 only tag" "" newest v1.0.0

    for name in v0.9.0 v0.10.0 v1.0.9 v1.0.10; do
        git tag "$name"
    done
    expect_ok "I78-AC1 numeric" "" newest v1.0.10

    for name in v2.0.0-rc.1 v3.0 V9.0.0 v09.0.0 x9.0.0 v1.0.10.1; do
        git tag "$name"
    done
    git branch v99.0.0
    expect_ok "I78-AC1 ignored" "" newest v1.0.10

    expect_error "I78-AC4 absent" "Release tag 'v1.0.11' is not among the fetched tags." newest v1.0.11

    expect_error "I78-AC2 lower patch" "Release tag 'v1.0.9' is older than tag 'v1.0.10'; only the highest version tag can be released." newest v1.0.9
    expect_error "I78-AC2 names the highest" "Release tag 'v0.9.0' is older than tag 'v1.0.10'; only the highest version tag can be released." newest v0.9.0

    git tag v9.9.9
    git switch -q -c side
    git commit -q --allow-empty -m side
    git tag -a v10.0.0 -m "annotated tag on a side branch"
    git switch -q main
    expect_error "I78-AC2 not on main, annotated v1.0.10" "Release tag 'v1.0.10' is older than tag 'v10.0.0'; only the highest version tag can be released." newest v1.0.10
    expect_error "I78-AC2 not on main, annotated v9.9.9" "Release tag 'v9.9.9' is older than tag 'v10.0.0'; only the highest version tag can be released." newest v9.9.9
    expect_ok "I78-AC1 annotated highest" "" newest v10.0.0

    git tag v99999999999999999999.0.0
    expect_error "I78-AC2 long field" "Release tag 'v1.0.0' is older than tag 'v99999999999999999999.0.0'; only the highest version tag can be released." newest v1.0.0
    expect_error "I78-AC2 long field below" "Release tag 'v10.0.0' is older than tag 'v99999999999999999999.0.0'; only the highest version tag can be released." newest v10.0.0
    expect_ok "I78-AC2 ignored passes" "" newest v99999999999999999999.0.0

    for bad in v1.2 'v1.2.3;id' ""; do
        expect_error "I78-AC3 '${bad}'" "$(tag_error "$bad")" newest "$bad"
    done
    expect_error "I78-AC3 line break" "Release tag 'v1.2.3%0A' is not of the form vMAJOR.MINOR.PATCH." newest $'v1.2.3\n'
    expect_error "I78-AC3 no argument" "$(tag_error "")" newest
)

no_tags_repo="${work}/newest-no-tags"
git init -q -b main "$no_tags_repo"
git -C "$no_tags_repo" config user.name test
git -C "$no_tags_repo" config user.email test@example.com
git -C "$no_tags_repo" config commit.gpgsign false
git -C "$no_tags_repo" config tag.gpgsign false
git -C "$no_tags_repo" commit -q --allow-empty -m first
(
    cd "$no_tags_repo"
    expect_error "I78-AC4 no tags" "Release tag 'v1.0.0' is not among the fetched tags." newest v1.0.0
)

step "AC2, AC8: Companion"
companion_out="${work}/companion"
run bash "$script" companion "$version" "$companion_out"
if ((rc != 0)); then
    echo "$out" >&2
fi
expect_equal "AC2 companion exit code" "0" "$rc"
zip_path="${companion_out}/Censio-${version}-win-x64.zip"
expect_equal "AC2 companion result" "$zip_path" "$(last_line)"
expect_equal "AC2 zip list" "Censio.Companion.exe" "$(unzip -Z1 "$zip_path")"
expect_equal "AC2 publish list" "Censio.Companion.exe" "$(find "${companion_out}/publish" -mindepth 1 -printf '%P\n')"
mkdir -p "$dry_run_dir"
cp "$zip_path" "$dry_run_dir/"
dll="src/Censio.Companion/obj/Release/net11.0-windows/win-x64/Censio.Companion.dll"
expect_ok "AC2 check passes" "" check-companion "${companion_out}/publish" "$dll" "$version"
extra="${work}/companion-extra"
mkdir "$extra"
ln "${companion_out}/publish/Censio.Companion.exe" "${extra}/Censio.Companion.exe"
printf 'x' > "${extra}/x.pdb"
expect_error "AC2 extra file" "The Companion publish output holds Censio.Companion.exe, x.pdb, expected Censio.Companion.exe only." check-companion "$extra" "$dll" "$version"
printf 'not part of the bundle' > "${work}/other.dll"
expect_error "AC2 dll not bundled" "Censio.Companion.exe does not bundle the checked Censio.Companion.dll." check-companion "${companion_out}/publish" "${work}/other.dll" "$version"
expect_error "AC8 companion version" "Censio.Companion.exe shows version '${version}', expected '${other_version}'." check-companion "${companion_out}/publish" "$dll" "$other_version"

# AC10: an exe whose bundle manifest lacks a path of the server's web assets fails with the path named. The case makes
# the path unfindable by changing its last byte in a copy of the real exe (the manifest entry is the length byte and the path).
for missing in "wwwroot/_framework/blazor.web.js" "Censio.Server.staticwebassets.endpoints.json"; do
    broken="${work}/companion-broken"
    rm -rf "$broken"
    mkdir "$broken"
    python3 -I - "${companion_out}/publish/Censio.Companion.exe" "${broken}/Censio.Companion.exe" "$missing" << 'PY'
import sys

source, target, path = sys.argv[1], sys.argv[2], sys.argv[3].encode("utf-8")
with open(source, "rb") as handle:
    data = bytearray(handle.read())
needle = bytes([len(path)]) + path
position = data.find(needle)
if position < 0:
    sys.exit("the bundle holds no entry " + path.decode("utf-8"))
while position >= 0:
    data[position + len(needle) - 1] ^= 0x20
    position = data.find(needle, position + 1)
with open(target, "wb") as handle:
    handle.write(data)
PY
    expect_error "AC10 missing ${missing}" "Censio.Companion.exe does not bundle ${missing}." check-companion "$broken" "$dll" "$version"
    rm -rf "$broken"
done

step "AC3, AC8: server image"
image_name="censio-release-test:${version}"
images+=("$image_name")
run bash "$script" image "$version" "$image_name"
if ((rc != 0)); then
    echo "$out" >&2
fi
expect_equal "AC3 image exit code" "0" "$rc"
image_id="$(last_line)"
expect_equal "AC3 image result" "$(image_id_of "$image_name")" "$image_id"
# The ID is a manifest digest in the containerd image store; the classic store has the config digest instead.
if [[ ! "$image_id" =~ ^sha256:[0-9a-f]{64}$ ]]; then
    fail "AC3 image id" "sha256 and 64 hex digits" "$image_id"
fi
expect_equal "AC3 platform" "linux/amd64" "$(docker image inspect --format '{{.Os}}/{{.Architecture}}' "$image_name")"
expect_error "AC8 image version" "The server image shows version '${version}', expected '${other_version}'." check-image "$image_name" "$other_version"

step "AC3: unhealthy image (E6)"
unhealthy_name="censio-release-test:unhealthy"
images+=("$unhealthy_name")
printf 'FROM %s\nENV CENSIO__DATADIRECTORY=relative\n' "$image_name" | docker build -q -t "$unhealthy_name" - > /dev/null
started=$SECONDS
expect_error "AC3 unhealthy" "The server image did not answer Healthy on /health within 60 s." check-image "$unhealthy_name" "$version"
if ((SECONDS - started > 70)); then
    fail "AC3 unhealthy" "an exited container ends the wait" "$((SECONDS - started)) s"
fi
expect_equal "AC3 containers left" "" "$(docker ps -a --filter name=censio-release-check- --format '{{.Names}}')"

step "AC3: image that exits at once (E6)"
exits_name="censio-release-test:exits"
images+=("$exits_name")
printf 'FROM %s\nENTRYPOINT ["false"]\n' "$image_name" | docker build -q -t "$exits_name" - > /dev/null
expect_error "AC3 exits at once" "The server image did not answer Healthy on /health within 60 s." check-image "$exits_name" "$version"
expect_equal "AC3 containers left after exit" "" "$(docker ps -a --filter name=censio-release-check- --format '{{.Names}}')"

step "AC3: push and promote-image against a local registry"
docker run -d --name "$registry_name" -p 127.0.0.1::5000 "$registry_image" > /dev/null
registry_port="$(docker port "$registry_name" 5000/tcp | sed -n '1p')"
registry_port="${registry_port##*:}"
for _ in $(seq 1 30); do
    if curl -fsS --max-time 2 "http://127.0.0.1:${registry_port}/v2/" > /dev/null 2>&1; then
        break
    fi
    sleep 1
done
registry_repo="127.0.0.1:${registry_port}/censio-test"
archive="${work}/censio-image.tar"
docker save -o "$archive" "$image_name"
expect_error "AC3 wrong image id" "The loaded image is ${image_id}, expected the checked image ${zero_digest}." push "$archive" "$zero_digest" "$registry_repo" "$version"
run bash "$script" push "$archive" "$image_id" "$registry_repo" "$version"
if ((rc != 0)); then
    echo "$out" >&2
fi
expect_equal "AC3 push exit code" "0" "$rc"
pushed_digest="$(last_line)"
expect_equal "AC3 pushed digest" "$(registry_digest "${registry_repo}:${version}")" "$pushed_digest"
pushed_kind="$(docker buildx imagetools inspect "${registry_repo}:${version}" --format '{{.Manifest.MediaType}} {{.Image.OS}}/{{.Image.Architecture}}')"
case "$pushed_kind" in
    "application/vnd.oci.image.manifest.v1+json linux/amd64" | "application/vnd.docker.distribution.manifest.v2+json linux/amd64") ;;
    *) fail "AC3 pushed manifest" "one image manifest for linux/amd64" "$pushed_kind" ;;
esac
echo "info: image ID ${image_id}, pushed digest ${pushed_digest}"

provenance_name="censio-release-test:provenance"
if build_tiny "$provenance_name" --provenance=true 2> /dev/null \
    && [[ "$(docker image inspect --format '{{.Descriptor.mediaType}}' "$provenance_name" 2> /dev/null || true)" == *index* ]]; then
    provenance_archive="${work}/provenance.tar"
    docker save -o "$provenance_archive" "$provenance_name"
    expect_error "AC3 provenance" "${registry_repo}:9.9.9 is not a single linux/amd64 image." push "$provenance_archive" "$(image_id_of "$provenance_name")" "$registry_repo" 9.9.9
else
    skipped+=("AC3 provenance: this Docker builds no attestation index")
fi

expect_error "AC3 promote form" "$(form_error digest)" promote-image "$registry_repo" "not-a-digest"
run bash "$script" promote-image "$registry_repo" "$pushed_digest"
if ((rc != 0)); then
    echo "$out" >&2
fi
expect_equal "AC3 promote exit code" "0" "$rc"
expect_equal "AC3 latest digest" "$pushed_digest" "$(registry_digest "${registry_repo}:latest")"
expect_equal "AC3 version digest kept" "$pushed_digest" "$(registry_digest "${registry_repo}:${version}")"

echo "release-check-test: all cases passed"
for note in "${skipped[@]}"; do
    echo "release-check-test: SKIPPED ${note}"
done
