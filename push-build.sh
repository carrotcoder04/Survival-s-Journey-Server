#!/usr/bin/env bash
# Commit và đẩy bản build của project này trong thư mục build chung (SurvivalsJourney-Server-Build, là một git repo).
# build.sh tự gọi script này sau khi build xong; chạy tay khi muốn đẩy lại bản build hiện có.
# Dùng:  ./push-build.sh [rid] [lời nhắn thêm]     rid mặc định linux-x64
# Chỉ commit thư mục <rid>/<tên project>, không đụng tới bản build của project khác.
# Chưa có remote thì chỉ commit; thêm remote bằng: git -C ../SurvivalsJourney-Server-Build remote add origin <url>
set -euo pipefail

PROJECT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
NAME="$(basename "$PROJECT_DIR")"
RID="${1:-linux-x64}"
NOTE="${2:-}"
PUBLISH_ROOT="${PUBLISH_ROOT:-$(dirname "$PROJECT_DIR")/SurvivalsJourney-Server-Build}"
TARGET="$RID/$NAME"

die() { echo "Lỗi: $*" >&2; exit 1; }
build_git() { git -C "$PUBLISH_ROOT" "$@"; }

[ -d "$PUBLISH_ROOT/$TARGET" ] || die "chưa có bản build $PUBLISH_ROOT/$TARGET, hãy chạy ./build.sh $RID"
build_git rev-parse --git-dir >/dev/null 2>&1 || die "$PUBLISH_ROOT chưa phải git repo (git -C \"$PUBLISH_ROOT\" init -b main)"

# Ghi lại commit nguồn để biết bản build lấy từ code nào
if source_rev="$(git -C "$PROJECT_DIR" rev-parse --short HEAD 2>/dev/null)"; then
    git -C "$PROJECT_DIR" diff --quiet HEAD || source_rev="$source_rev (có thay đổi chưa commit)"
else
    source_rev="không rõ"
fi

message="$NAME $RID: build từ $source_rev"
[ -n "$NOTE" ] && message="$message - $NOTE"

[ -f "$PUBLISH_ROOT/.gitignore" ] || printf '.DS_Store\n*.tar.gz\n' > "$PUBLISH_ROOT/.gitignore"
build_git add -A -- "$TARGET" .gitignore
if build_git diff --cached --quiet -- "$TARGET" .gitignore; then
    echo "==> $TARGET không có thay đổi, bỏ qua commit"
else
    build_git commit -q -m "$message" -- "$TARGET" .gitignore
    echo "==> Đã commit: $message"
fi

if build_git remote get-url origin >/dev/null 2>&1; then
    branch="$(build_git rev-parse --abbrev-ref HEAD)"
    for delay in 0 2 4 8 16; do
        sleep "$delay"
        if build_git push -u origin "$branch"; then
            echo "==> Đã đẩy lên origin/$branch"
            exit 0
        fi
        echo "Đẩy thất bại, thử lại..." >&2
    done
    die "không đẩy được lên origin"
else
    echo "==> Chưa có remote 'origin', mới chỉ commit. Thêm bằng: git -C \"$PUBLISH_ROOT\" remote add origin <url>"
fi
