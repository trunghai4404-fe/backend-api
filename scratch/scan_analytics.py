import re

file_path = r"d:\LENOVO\Documents\DoAnTotNghiep\src\cms\charging-cms\src\features\analytics\pages\AnalyticsPage.tsx"

with open(file_path, "r", encoding="utf-8") as f:
    lines = f.readlines()

for idx, line in enumerate(lines):
    if "fontSize" in line or "font-size" in line:
        print(f"Line {idx+1}: {line.strip()}")
