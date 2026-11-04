"""Authoring-time generator for the committed, static Report Center RDLC files.

Keeps the header, table styling and page footer from the legacy voucher layout.
The web application never executes this script or edits RDLC definitions.
"""

from copy import deepcopy
from pathlib import Path
import xml.etree.ElementTree as ET

ROOT = Path(__file__).resolve().parents[2]
SOURCE = ROOT / "src/CBK.Web/Reports/PurchaseOrderVoucher.rdlc"
OUTPUT = ROOT / "src/CBK.Web/Reports"
NS = "http://schemas.microsoft.com/sqlserver/reporting/2016/01/reportdefinition"
RD = "http://schemas.microsoft.com/SQLServer/reporting/reportdesigner"
ET.register_namespace("", NS)
ET.register_namespace("rd", RD)

REPORTS = {
    "stock": ("Stock Report", "تقرير المخزون", [
        ("Location", "Location", "الموقع"), ("ItemCode", "Item code", "رمز الصنف"),
        ("Item", "Item", "الصنف"), ("Category", "Category", "الفئة"),
        ("Brand", "Brand", "العلامة"), ("OpeningQty", "Opening", "الافتتاحي"),
        ("ReceivedQty", "Received", "المستلم"), ("TransferredQty", "Transfer", "التحويل"),
        ("CurrentQty", "Current", "الحالي")]),
    "opening": ("Opening Stock Report", "تقرير المخزون الافتتاحي", [
        ("OpeningNo", "Opening no", "رقم الافتتاح"), ("Date", "Date", "التاريخ"),
        ("Location", "Location", "الموقع"), ("ItemCode", "Item code", "رمز الصنف"),
        ("Item", "Item", "الصنف"), ("Category", "Category", "الفئة"),
        ("Quantity", "Quantity", "الكمية"), ("Cost", "Cost", "التكلفة"),
        ("Sale", "Sale", "البيع")]),
    "purchase": ("Purchase Order Report", "تقرير أوامر الشراء", [
        ("PoNo", "PO no", "رقم الأمر"), ("PoDate", "PO date", "تاريخ الأمر"),
        ("Supplier", "Supplier", "المورد"), ("ItemCode", "Item code", "رمز الصنف"),
        ("Item", "Item", "الصنف"), ("Quantity", "Quantity", "الكمية"),
        ("Cost", "Cost", "التكلفة"), ("Sale", "Sale", "البيع"),
        ("Status", "Status", "الحالة")]),
    "receiving": ("Receiving Report", "تقرير الاستلام", [
        ("ReceivingNo", "Receiving no", "رقم الاستلام"), ("Date", "Date", "التاريخ"),
        ("Type", "Type", "النوع"), ("PoNo", "PO no", "رقم الأمر"),
        ("Supplier", "Supplier", "المورد"), ("ItemCode", "Item code", "رمز الصنف"),
        ("Item", "Item", "الصنف"), ("OrderedQty", "Ordered", "المطلوب"),
        ("ReceivedQty", "Received", "المستلم"), ("Cost", "Cost", "التكلفة"),
        ("Sale", "Sale", "البيع")]),
    "transfer": ("Transfer Report", "تقرير التحويلات", [
        ("TransferNo", "Transfer no", "رقم التحويل"), ("Requested", "Requested", "الطلب"),
        ("FromLocation", "From", "من"), ("ToLocation", "To", "إلى"),
        ("ItemCode", "Item code", "رمز الصنف"), ("Item", "Item", "الصنف"),
        ("Quantity", "Quantity", "الكمية"), ("Status", "Status", "الحالة"),
        ("ApprovedBy", "Approved by", "الموافق"), ("ApprovedDate", "Approved", "الموافقة"),
        ("TransferDate", "Transferred", "التحويل")]),
    "location": ("Location-wise Stock", "المخزون حسب الموقع", [
        ("Location", "Location", "الموقع"), ("ItemCode", "Item code", "رمز الصنف"),
        ("Item", "Item", "الصنف"), ("Category", "Category", "الفئة"),
        ("Unit", "Unit", "الوحدة"), ("Quantity", "Quantity", "الكمية")]),
    "supplier": ("Supplier-wise Purchase", "المشتريات حسب المورد", [
        ("SupplierCode", "Supplier code", "رمز المورد"), ("Supplier", "Supplier", "المورد"),
        ("PurchaseOrders", "Purchase orders", "أوامر الشراء"),
        ("OrderedQty", "Ordered qty", "الكمية المطلوبة"),
        ("KnownCostTotal", "Known cost", "التكلفة المعروفة")]),
}


def tag(name):
    return f"{{{NS}}}{name}"


def sub(parent, name, value=None, **attrs):
    node = ET.SubElement(parent, tag(name), attrs)
    if value is not None:
        node.text = value
    return node


for key, (english, arabic, columns) in REPORTS.items():
    for lang, title in (("en", english), ("ar", arabic)):
        tree = ET.parse(SOURCE)
        root = tree.getroot()
        dataset = root.find(f".//{tag('DataSet')}")
        dataset.set("Name", "ReportRows")
        fields = dataset.find(tag("Fields"))
        fields.clear()
        for name, _, _ in columns:
            field = sub(fields, "Field", Name=name)
            sub(field, "DataField", name)

        parameters = root.find(tag("ReportParameters"))
        parameters.clear()
        parameter = sub(parameters, "ReportParameter", Name="FilterSummary")
        sub(parameter, "DataType", "String")
        sub(parameter, "Prompt", "FilterSummary")

        section = root.find(f".//{tag('ReportSection')}")
        body = section.find(tag("Body"))
        items = body.find(tag("ReportItems"))
        textboxes = [node for node in items if node.tag == tag("Textbox")]
        for node in textboxes[3:]:
            items.remove(node)
        textboxes[0].find(f".//{tag('Value')}").text = "CBK"
        textboxes[1].find(f".//{tag('Value')}").text = title
        textboxes[2].find(f".//{tag('Value')}").text = "=Parameters!FilterSummary.Value"
        textboxes[2].find(tag("Top")).text = "1.4cm"

        tablix = items.find(tag("Tablix"))
        tablix.set("Name", "ReportDetails")
        tablix.find(tag("DataSetName")).text = "ReportRows"
        tablix.find(tag("Top")).text = "2.15cm"
        wide = len(columns) > 8
        width = 27.7 if wide else 19.0
        tablix.find(tag("Width")).text = f"{width}cm"
        tablix.find(tag("Height")).text = "1.6cm"
        body.find(tag("Height")).text = "4cm"
        section.find(tag("Width")).text = f"{width}cm"
        page = section.find(tag("Page"))
        if wide:
            page.find(tag("PageWidth")).text = "29.7cm"
            page.find(tag("PageHeight")).text = "21cm"
        footer = page.find(tag("PageFooter"))
        for textbox in footer.iter(tag("Textbox")):
            textbox.find(tag("Left")).text = f"{width - 3.8:.1f}cm"

        body_node = tablix.find(tag("TablixBody"))
        width_nodes = body_node.find(tag("TablixColumns"))
        width_nodes.clear()
        name_index = next((i for i, (name, _, _) in enumerate(columns) if name == "Item"),
                          next((i for i, (name, _, _) in enumerate(columns) if name == "Supplier"), None))
        fixed = [3.6 if i == name_index else 0 for i in range(len(columns))]
        other = (width - sum(fixed)) / (len(columns) - (1 if name_index is not None else 0))
        for i in range(len(columns)):
            col = sub(width_nodes, "TablixColumn")
            sub(col, "Width", f"{fixed[i] or other:.4f}cm")

        rows = body_node.find(tag("TablixRows"))
        header, detail = list(rows)[:2]
        rows.clear()
        rows.extend([header, detail])
        for row, is_header in ((header, True), (detail, False)):
            cells = row.find(tag("TablixCells"))
            source = deepcopy(list(cells)[0 if is_header else 1])
            cells.clear()
            for i, (name, en_label, ar_label) in enumerate(columns):
                cell = deepcopy(source)
                textbox = cell.find(f".//{tag('Textbox')}")
                textbox.set("Name", f"{key}_{lang}_{'h' if is_header else 'd'}_{i}")
                textbox.find(f".//{tag('Value')}").text = (
                    ar_label if lang == "ar" else en_label) if is_header else f"=Fields!{name}.Value"
                cells.append(cell)
        col_members = tablix.find(f"./{tag('TablixColumnHierarchy')}/{tag('TablixMembers')}")
        col_members.clear()
        for _ in columns:
            sub(col_members, "TablixMember")
        row_members = tablix.find(f"./{tag('TablixRowHierarchy')}/{tag('TablixMembers')}")
        for node in list(row_members)[2:]:
            row_members.remove(node)
        row_members[1].find(tag("Group")).set("Name", f"{key}_{lang}_detail_group")
        tree.write(OUTPUT / f"{key}-{lang}.rdlc", encoding="utf-8", xml_declaration=True)

print("Generated 14 static report definitions.")
