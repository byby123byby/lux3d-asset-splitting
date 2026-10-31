#!/bin/bash
# 代理对 github.com 间歇性 502，循环重试推送（LFS 对象按单文件幂等续传）。
cd "D:/Agent/2026-10-31-10-32-37/lux3d-repo" || exit 1
export GIT_TERMINAL_PROMPT=0

MAX=40
for i in $(seq 1 $MAX); do
  echo "[$(date +%H:%M:%S)] attempt $i/$MAX"
  if ! timeout 40 git ls-remote origin main >/dev/null 2>&1; then
    echo "  github.com 不可达（代理 502），30s 后重试"
    sleep 30
    continue
  fi
  echo "  连通，开始推送"
  out=$(timeout 900 git -c lfs.concurrenttransfers=2 push origin main 2>&1)
  rc=$?
  echo "$out" | tail -6
  if [ $rc -eq 0 ]; then
    echo "PUSH_OK"
    exit 0
  fi
  echo "  推送失败 rc=$rc，30s 后重试"
  sleep 30
done
echo "PUSH_FAILED"
exit 1
