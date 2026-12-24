"""更新已填写的安顺工作簿中的标识，保留客户填写的其他单元格。"""

import json
import os

import pyodbc
from openpyxl import load_workbook
from openpyxl.comments import Comment

from generate_anshun_excel import (
    CONTROLLER_SQL,
    DETECTOR_SQL,
    OUTPUT,
    PROJECT_SQL,
    SOURCE_CONFIG,
    fetch_rows,
)


def load_source():
    settings = json.loads(SOURCE_CONFIG.read_text(encoding="utf-8-sig"))
    source = next(
        item["ConnectionString"]
        for item in settings["ConnectionStrings"]["Sqlserver"]
        if item["ConfigId"] == "YunKong"
    )
    parts = dict(item.split("=", 1) for item in source.split(";") if "=" in item)
    connection_string = (
        "DRIVER={ODBC Driver 17 for SQL Server};"
        f"SERVER={parts['Server']};DATABASE={parts['Database']};"
        f"UID={parts['User']};PWD={parts['Password']};"
        "TrustServerCertificate=yes;Connection Timeout=10"
    )
    with pyodbc.connect(connection_string, timeout=10) as connection:
        return (
            fetch_rows(connection, PROJECT_SQL),
            fetch_rows(connection, CONTROLLER_SQL),
            fetch_rows(connection, DETECTOR_SQL),
        )


def main():
    projects, controllers, detectors = load_source()
    if (len(projects), len(controllers), len(detectors)) != (204, 206, 327):
        raise RuntimeError("数据库记录数变化，已停止修改工作簿。")

    project_by_id = {int(row["ProID"]): row for row in projects}
    controller_by_pk = {str(row["ControllerPk"]): row for row in controllers}
    controller_by_marker = {f'shiny-{str(row["IMEI"]).strip()}': row for row in controllers}
    detector_by_pk = {str(row["DetectorPk"]): row for row in detectors}
    detector_by_marker = {
        f'shiny-{row["ProID"]}-{row["CtrID"]}-{row["DevID"]}': row for row in detectors
    }
    point_ids = [f'shiny-{str(row["IMEI"]).strip()}' for row in controllers]
    device_ids = [f'shiny-{row["ProID"]}-{row["CtrID"]}-{row["DevID"]}' for row in detectors]
    if (
        len(project_by_id) != 204
        or len(controller_by_pk) != 206
        or len(detector_by_pk) != 327
        or len(set(point_ids)) != 206
        or len(set(device_ids)) != 327
        or any(not row["IMEI"] for row in controllers)
        or any(len(value) > 64 for value in [*point_ids, *device_ids])
    ):
        raise RuntimeError("新标识为空、重复或超过长度限制，已停止修改工作簿。")

    book = load_workbook(OUTPUT)
    users, points, devices = book.worksheets
    if (users.max_row - 1, points.max_row - 1, devices.max_row - 1) != (204, 206, 327):
        raise RuntimeError("工作簿行数与数据库不符，已停止修改。")

    for row in range(2, users.max_row + 1):
        pro_id = int(users.cell(row, 1).value)
        if pro_id not in project_by_id:
            raise RuntimeError(f"用户表出现未知 ProID：{pro_id}")
        users.cell(row, 16).value = f"shiny-{pro_id}"

    for row in range(2, points.max_row + 1):
        pro_id = int(points.cell(row, 1).value)
        old_key = str(points.cell(row, 9).value)
        source = controller_by_pk.get(old_key) or controller_by_marker.get(old_key)
        if source is None or int(source["ProID"]) != pro_id:
            raise RuntimeError(f"监测点第 {row} 行无法匹配控制器主键。")
        points.cell(row, 9).value = f'shiny-{str(source["IMEI"]).strip()}'
        points.cell(row, 6).value = f"shiny-{pro_id}"

    for row in range(2, devices.max_row + 1):
        pro_id = int(devices.cell(row, 1).value)
        old_key = str(devices.cell(row, 16).value)
        source = detector_by_pk.get(old_key) or detector_by_marker.get(old_key)
        if source is None or int(source["ProID"]) != pro_id:
            raise RuntimeError(f"监测设备第 {row} 行无法匹配探测器主键。")
        devices.cell(row, 16).value = f'shiny-{source["ProID"]}-{source["CtrID"]}-{source["DevID"]}'
        devices.cell(row, 3).value = f'shiny-{str(source["ControllerIMEI"]).strip()}'

    for sheet, column in [(users, 16), (points, 9), (devices, 16)]:
        sheet.cell(1, column).comment = Comment(
            "用户 shiny-ProID；监测点 shiny-控制器IMEI；监测设备 shiny-ProID-CtrID-DtcID。",
            "标识规则",
        )
    book.calculation.fullCalcOnLoad = True
    book.calculation.forceFullCalc = True

    temporary = OUTPUT.with_name(".anshun_ids_update_tmp.xlsx")
    book.save(temporary)
    try:
        os.replace(temporary, OUTPUT)
        print("已更新原工作簿：用户 204、监测点 206、监测设备 327。")
    except PermissionError:
        alternate = OUTPUT.with_name("安顺生命线字段填写表_204项目_标识修订.xlsx")
        os.replace(temporary, alternate)
        print("原工作簿被占用；已保存标识修订副本。")


if __name__ == "__main__":
    main()
