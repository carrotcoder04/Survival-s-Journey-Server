#!/usr/bin/env bash
# Build SurvivalsJourneyServer cho Linux, dạng framework-dependent (không kèm .NET runtime, server cần cài sẵn .NET Runtime 10).
# Dùng:  ./build.sh [rid] [--no-push]     rid mặc định linux-x64, máy ARM (Graviton) dùng linux-arm64
#        Mặc định build xong sẽ commit và đẩy thư mục build (push-build.sh); --no-push để bỏ qua.
# Kết quả: ../SurvivalsJourney-Server-Build/<rid>/SurvivalsJourneyServer/
#          chạy trên server: DOTNET_ENVIRONMENT=Production dotnet SurvivalsJourneyServer.dll
set -euo pipefail

PROJECT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
PUSH=true
RID=linux-x64
for arg in "$@"; do
    case "$arg" in
        --no-push) PUSH=false ;;
        *) RID="$arg" ;;
    esac
done
CONFIGURATION="${CONFIGURATION:-Release}"
# Thư mục build riêng của SurvivalsJourney, mặc định Server/SurvivalsJourney-Server-Build/<rid>
PUBLISH_ROOT="${PUBLISH_ROOT:-$(dirname "$PROJECT_DIR")/SurvivalsJourney-Server-Build}"
OUT="$PUBLISH_ROOT/$RID/SurvivalsJourneyServer"

command -v dotnet >/dev/null || { echo "Lỗi: chưa cài .NET SDK" >&2; exit 1; }

echo "==> Build SurvivalsJourneyServer ($RID, $CONFIGURATION)"
rm -rf "$OUT"
dotnet publish "$PROJECT_DIR/SurvivalsJourneyServer.csproj" -c "$CONFIGURATION" -r "$RID" --self-contained false -o "$OUT"

# Không mang cấu hình Development (connection string, secret dev) và file debug lên server
rm -f "$OUT"/*.Development.json "$OUT"/*.pdb

echo "==> Xong: $OUT"

if [ "$PUSH" = true ]; then
    PUBLISH_ROOT="$PUBLISH_ROOT" "$PROJECT_DIR/push-build.sh" "$RID"
fi
