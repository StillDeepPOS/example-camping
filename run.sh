#!/bin/sh
# StillDeep Camping on Linux or macOS: builds one program and starts it against the hosted demo
# (demo/demo-identity.enc). Needs only the .NET SDK of global.json; Linux needs OpenSSL 3.5 or later (ML-KEM, ML-DSA).
#
#   ./run.sh [front-desk|store|nightclub|staff|website] [--lang en]     front-desk without a name
set -e
cd "$(dirname "$0")"
program=front-desk
case "${1:-}" in
    ''|-*) ;;
    *) program=$1; shift ;;
esac
case "$program" in
    front-desk) project=FrontDesk ;;
    store) project=Store ;;
    nightclub) project=Nightclub ;;
    staff) project=Staff ;;
    website) project=Website; echo "Website: http://localhost:5280" ;;
    *) echo "Unknown program: $program (front-desk, store, nightclub, staff, website)" >&2; exit 2 ;;
esac
exec dotnet run --project "Camping/$project" -c Debug -- "$@"
