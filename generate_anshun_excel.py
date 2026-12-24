"""从云控库生成安顺接口字段填写表；连接信息读取复制来源项目的配置。"""

import json
from datetime import datetime, timedelta, timezone
from pathlib import Path

import pyodbc
from openpyxl import Workbook
from openpyxl.comments import Comment
from openpyxl.styles import Alignment, Font, PatternFill
from openpyxl.utils import get_column_letter
from openpyxl.worksheet.datavalidation import DataValidation


ROOT = Path(__file__).resolve().parent
SOURCE_CONFIG = ROOT.parent / "苏州城市生命线二期转发软件" / "SuZhouShengMinXian2" / "appsettings.Production.json"
OUTPUT = ROOT / "安顺生命线字段填写表_204项目.xlsx"

PROJECT_SQL = """
SELECT p.id AS ProjectPk, p.ProID, p.ProName, p.ProAddr, p.CreateTime
FROM ProjectTable AS p
WHERE p.RegionGroupID = 18
  AND p.BeltlineGroupID IN (
      SELECT g.BeltlineGroupID FROM ProGroupTable AS g
      WHERE g.RegionGroupID = 18 AND g.GroupName LIKE N'%安顺%'
  )
ORDER BY p.ProID
"""

CONTROLLER_SQL = """
SELECT c.ProID, c.id AS ControllerPk, c.DevID AS ControllerId,
       c.Name AS ControllerName, c.IMEI, c.DevProp,
       d.id AS DetectorId, d.Addr AS DetectorAddr, d.Lng, d.Lat
FROM ControllerTable AS c
OUTER APPLY (
    SELECT TOP 1 d.id, d.Addr, d.Lng, d.Lat
    FROM DetectorTable AS d
    WHERE d.ProID = c.ProID AND d.CtrID = c.DevID
    ORDER BY d.id
) AS d
WHERE c.ProID IN (
    SELECT p.ProID FROM ProjectTable AS p
    WHERE p.RegionGroupID = 18
      AND p.BeltlineGroupID IN (
          SELECT g.BeltlineGroupID FROM ProGroupTable AS g
          WHERE g.RegionGroupID = 18 AND g.GroupName LIKE N'%安顺%'
      )
)
ORDER BY c.ProID, c.DevID, c.id
"""

DETECTOR_SQL = """
SELECT d.ProID, d.id AS DetectorPk, d.CtrID, d.DevID, d.DevProp AS DetectorDevProp,
       c.id AS ControllerPk, c.IMEI AS ControllerIMEI,
       c.Name AS ControllerName, c.DevProp AS ControllerDevProp
FROM DetectorTable AS d
JOIN ControllerTable AS c ON c.ProID = d.ProID AND c.DevID = d.CtrID
WHERE d.ProID IN (
    SELECT p.ProID FROM ProjectTable AS p
    WHERE p.RegionGroupID = 18
      AND p.BeltlineGroupID IN (
          SELECT g.BeltlineGroupID FROM ProGroupTable AS g
          WHERE g.RegionGroupID = 18 AND g.GroupName LIKE N'%安顺%'
      )
)
ORDER BY d.ProID, d.CtrID, d.DevID, d.id
"""

USER_FIELDS = [
    "行政区划代码", "所属企业", "用户类型", "非居民用户类型", "用户信息", "详细地址", "启用日期",
    "气源种类", "供气单位", "是否重点用气场所", "报警器", "是否有切断装置",
    "居民用户数", "原始库主键标志", "数据同步状态", "同步时间",
]
POINT_FIELDS = [
    "行政区划代码", "点位名称", "监测类型", "设施编码", "监测位置",
    "空间信息", "原始库主键标志", "数据同步状态", "同步时间",
]
DEVICE_FIELDS = [
    "点位标识码", "设备类型", "设备名称", "所属分类", "设备型号",
    "监测指标", "采集频率（分钟）", "上传频率（分钟）", "设备状态", "厂商名称",
    "安装日期", "安装维护单位", "供电方式", "原始库主键标志", "数据同步状态", "同步时间",
]

HELP = {
    "用户类型": "居民用户按文档只需填写行政区划代码、所属企业、居民用户数。",
    "非居民用户类型": "用户类型为非居民时必填。",
    "是否重点用气场所": "请选择“是”或“否”。",
    "是否有切断装置": "请选择“是”或“否”。",
    "设施编码": "自动关联相同 ProID 在“燃气用户”工作表中的原始库主键标志。",
    "空间信息": '取该控制器下首个探测器的经纬度，格式：Point(经度 纬度)。',
    "点位标识码": "预填同一控制器在“监测点”工作表的原始库主键标志。",
    "设备类型": "按文档附录预填“可燃气体探测器”；若实际设备类型不同请修改。",
    "监测指标": "按文档附录预填“可燃气体浓度”；若实际指标不同请修改。",
    "原始库主键标志": "按约定生成稳定标识：用户 shiny-ProID；点位 shiny-IMEI；设备 shiny-ProID-CtrID-DtcID。",
    "数据同步状态": "预填“新增”；后续更新、删除请选对应中文状态。",
    "同步时间": "接口发送时由程序生成；本表无需填写。",
}

OPTION_CODES = {
    "用户类型": {"居民": 1, "非居民": 2},
    "非居民用户类型": {"餐饮业": 1, "工业": 2, "住宿业": 3, "商贸服务业": 4, "教育": 5, "医疗": 6, "社会保障": 7, "机关事业单位": 8},
    "气源种类": {"天然气": 1, "液化石油气": 2, "其他": 3},
    "是否重点用气场所": {"否": 0, "是": 1},
    "报警器": {"家用报警器": 1, "商用报警器": 2},
    "是否有切断装置": {"否": 0, "是": 1},
    "监测类型": {"管网": 1, "厂站": 2, "居民用户": 3, "非居民用户": 4},
    "设备类型": {"可燃气体探测器": "RQ01", "燃气压力设备": "RQ02", "流量计": "RQ03", "温度传感器": "RQ04", "液位传感器": "RQ05", "压力温度二合一": "RQ07", "位移监测设备": "RQ08", "电位监测设备": "RQ09"},
    "所属分类": {"建成区域": 1, "建成区域且三重一大区域": 2, "三重一大区域": 3, "其他区域": 9},
    "监测对象": {"风险较大及以上地区": 1, "重点区域": 2, "重点场所": 3, "重要设施": 4, "其他": 9},
    "监测指标": {"可燃气体浓度": "RQ0101", "燃气压力": "RQ0201", "流量": "RQ0301", "温度": "RQ0401", "液位": "RQ0501", "二合一压力": "RQ0701", "二合一温度": "RQ0702", "位移": "RQ0801", "电位": "RQ0901"},
    "设备状态": {"未使用": 1, "正常": 2, "试运行": 3, "故障": 4, "维修": 5, "报废": 6},
    "数据同步状态": {"新增": "I", "更新": "U", "删除": "D"},
}


def fetch_rows(connection, sql):
    cursor = connection.cursor()
    cursor.execute(sql)
    columns = [column[0] for column in cursor.description]
    return [dict(zip(columns, row)) for row in cursor.fetchall()]


def local_date(value):
    if value is None or str(value).strip() == "":
        return None
    try:
        timestamp = float(value)
        if timestamp > 100_000_000_000:
            timestamp /= 1000
        return datetime.fromtimestamp(timestamp, timezone(timedelta(hours=8))).date().isoformat()
    except (ValueError, OverflowError):
        try:
            return datetime.fromisoformat(str(value)).date().isoformat()
        except ValueError:
            return None


def make_sheet(book, name, fields, rows):
    sheet = book.create_sheet(name)
    headers = ["ProID", "ProName", *fields]
    sheet.append(headers)
    header_fill = PatternFill("solid", fgColor="244062")
    input_fill = PatternFill("solid", fgColor="FFF2CC")
    known_fill = PatternFill("solid", fgColor="E2F0D9")
    for column, label in enumerate(headers, 1):
        cell = sheet.cell(1, column)
        cell.fill = header_fill
        cell.font = Font(color="FFFFFF", bold=True)
        cell.alignment = Alignment(horizontal="center", vertical="center", wrap_text=True)
        if label in HELP:
            cell.comment = Comment(HELP[label], "接口文档")
        sheet.column_dimensions[get_column_letter(column)].width = 22 if column > 2 else 18
        if label in OPTION_CODES:
            choices = ",".join(OPTION_CODES[label])
            rule = DataValidation(type="list", formula1=f'"{choices}"', allow_blank=True)
            rule.error = "请选择下拉列表中的值"
            rule.errorTitle = "填写错误"
            rule.showErrorMessage = True
            sheet.add_data_validation(rule)
            rule.add(f"{get_column_letter(column)}2:{get_column_letter(column)}{len(rows) + 1}")
    sheet.column_dimensions["B"].width = 34
    sheet.row_dimensions[1].height = 34
    for row in rows:
        sheet.append([row.get(label) for label in headers])
        for cell in sheet[sheet.max_row]:
            cell.fill = known_fill if cell.value is not None and cell.value != "" else input_fill
            cell.alignment = Alignment(vertical="center")
    sheet.freeze_panes = "C2"
    sheet.auto_filter.ref = sheet.dimensions
    sheet.sheet_view.showGridLines = False


def main():
    settings = json.loads(SOURCE_CONFIG.read_text(encoding="utf-8-sig"))
    source = next(item["ConnectionString"] for item in settings["ConnectionStrings"]["Sqlserver"]
                  if item["ConfigId"] == "YunKong")
    parts = dict(item.split("=", 1) for item in source.split(";") if "=" in item)
    connection_string = (
        "DRIVER={ODBC Driver 17 for SQL Server};"
        f"SERVER={parts['Server']};DATABASE={parts['Database']};"
        f"UID={parts['User']};PWD={parts['Password']};"
        "TrustServerCertificate=yes;Connection Timeout=10"
    )
    with pyodbc.connect(connection_string, timeout=10) as connection:
        projects = fetch_rows(connection, PROJECT_SQL)
        controllers = fetch_rows(connection, CONTROLLER_SQL)
        detectors = fetch_rows(connection, DETECTOR_SQL)
    if len(projects) != 204 or len({row["ProID"] for row in projects}) != 204:
        raise RuntimeError(f"预期 204 个不同项目，实际返回 {len(projects)} 行；未生成 Excel。")

    projects_by_id = {row["ProID"]: row for row in projects}
    users = []
    for project in projects:
        users.append({
            "ProID": project["ProID"], "ProName": project["ProName"],
            "行政区划代码": "320481", "所属企业": "rq_as",
            "用户类型": "非居民",
            "用户信息": project["ProName"], "详细地址": project["ProAddr"],
            "启用日期": local_date(project["CreateTime"]),
            "原始库主键标志": f'shiny-{project["ProID"]}', "数据同步状态": "新增",
        })

    points = []
    for controller in controllers:
        project = projects_by_id[controller["ProID"]]
        marker = f'shiny-{str(controller["IMEI"]).strip()}'
        common = {"ProID": controller["ProID"], "ProName": project["ProName"]}
        space = None
        if controller["Lng"] and controller["Lat"]:
            space = f'Point({str(controller["Lng"]).strip()} {str(controller["Lat"]).strip()})'
        facility_code = f'shiny-{controller["ProID"]}'
        points.append({
            **common, "行政区划代码": "320481", "点位名称": controller["ControllerName"],
            "监测类型": "非居民用户", "设施编码": facility_code,
            "监测位置": controller["DetectorAddr"], "空间信息": space,
            "原始库主键标志": marker, "数据同步状态": "新增",
        })

    devices = []
    for detector in detectors:
        project = projects_by_id[detector["ProID"]]
        common = {"ProID": detector["ProID"], "ProName": project["ProName"]}
        detector_props = json.loads(detector["DetectorDevProp"] or "{}")
        controller_props = json.loads(detector["ControllerDevProp"] or "{}")
        devices.append({
            **common, "点位标识码": f'shiny-{str(detector["ControllerIMEI"]).strip()}',
            "设备类型": "可燃气体探测器",
            "设备名称": detector["ControllerName"], "所属分类": "其他区域",
            "设备型号": detector_props.get("DevType"),
            "监测指标": "可燃气体浓度", "采集频率（分钟）": 6,
            "上传频率（分钟）": 12, "设备状态": "正常", "厂商名称": "上海线友",
            "安装日期": local_date(controller_props.get("createtime")),
            "安装维护单位": "上海线友", "供电方式": "市电",
            "原始库主键标志": f'shiny-{detector["ProID"]}-{detector["CtrID"]}-{detector["DevID"]}',
            "数据同步状态": "新增",
        })

    book = Workbook()
    book.remove(book.active)
    make_sheet(book, "燃气用户_204项目", USER_FIELDS, users)
    make_sheet(book, "监测点_控制器", POINT_FIELDS, points)
    make_sheet(book, "监测设备_探测器", DEVICE_FIELDS, devices)
    book.calculation.fullCalcOnLoad = True
    book.calculation.forceFullCalc = True
    book.save(OUTPUT)
    print(f"已生成：{OUTPUT.name}；项目 {len(users)} 行，监测点 {len(points)} 行，监测设备 {len(devices)} 行。")


if __name__ == "__main__":
    main()
