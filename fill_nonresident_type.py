"""按项目名称初填燃气用户的非居民用户类型；无法判断的留空。"""

import os
import re
import sys
from collections import Counter
from pathlib import Path

from openpyxl import load_workbook
from openpyxl.comments import Comment
from openpyxl.styles import PatternFill


FILE = Path(__file__).resolve().parent / "安顺生命线字段填写表_204项目.xlsx"


def category(name: str) -> str | None:
    if not name:
        return None
    if re.search(r"大学|中学|学校|学院", name):
        return "教育"
    if re.search(r"医院|诊所|体检中心|医疗", name):
        return "医疗"
    if re.search(r"人民政府|税务局|分局", name):
        return "机关事业单位"
    if re.search(r"民宿|客栈|酒店|美宿", name):
        return "住宿业"
    # 这些名称指设施或农业企业，不能只因含“锅炉”“农庄”判为工业或餐饮。
    if re.search(r"门站|调压站|农庄生态农业发展", name):
        return None
    if re.search(
        r"小吃|饭店|面馆|面店|拉面|牛肉汤|包子|快餐|火锅|鱼府|点心|鱼馆|冒菜|锅盖面|美食|私房菜|菜馆|卤菜|面饼|蛋糕|馒头|奶茶|烧烤|餐厅|面包|餐饮|农庄|酒楼|龙虾|烤鱼|食府|汤包|麻辣烫|餐馆|酒馆|鸡煲",
        name,
    ):
        return "餐饮业"
    if re.search(r"制造|机械|铸锻|新材料|智能装备|洁净系统|羽绒服饰|包装印务|科技集团", name):
        return "工业"
    if re.search(r"商店|食品店|生活广场|体育文化传播|浴场|旅游文化|电梯安装", name):
        return "商贸服务业"
    return None


def main():
    book = load_workbook(FILE)
    sheet = book["燃气用户_204项目"]
    columns = {cell.value: cell.column for cell in sheet[1]}
    type_column = columns["非居民用户类型"]
    counts = Counter()
    uncertain = []
    for row in range(2, sheet.max_row + 1):
        name = str(sheet.cell(row, columns["ProName"]).value or "")
        cell = sheet.cell(row, type_column)
        chosen = category(name)
        if chosen is None:
            if cell.value is None:
                uncertain.append((sheet.cell(row, columns["ProID"]).value, name))
            continue
        if cell.value is None:
            cell.value = chosen
            cell.fill = PatternFill("solid", fgColor="E2F0D9")
            cell.comment = Comment("依据项目名称初步判断，请客户核对。", "项目分类")
        counts[str(cell.value)] += 1

    print("分类数量：", dict(counts), "未分类：", len(uncertain))
    print("未分类项目：", uncertain)
    if "--dry-run" in sys.argv:
        return
    temp = FILE.with_name(".anshun_type_update_tmp.xlsx")
    book.save(temp)
    os.replace(temp, FILE)


if __name__ == "__main__":
    main()
