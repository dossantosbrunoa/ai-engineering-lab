# LAB-007 reference environment. Development only: it regenerates the test fixtures next to this file and is never
# needed to build, run or test the lab. Versions are pinned (same as the Module 02 feasibility spike).
FROM python:3.12-slim
ENV PIP_NO_CACHE_DIR=1 PYTHONDONTWRITEBYTECODE=1 HF_HUB_DISABLE_TELEMETRY=1 HF_HUB_OFFLINE=1
COPY requirements.lock /requirements.lock
RUN pip install --index-url https://download.pytorch.org/whl/cpu "torch==2.15.0+cpu" \
 && pip install -r /requirements.lock \
 && pip freeze > /pip-freeze.txt
WORKDIR /work
