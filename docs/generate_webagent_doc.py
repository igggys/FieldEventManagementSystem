# -*- coding: utf-8 -*-
import os

from docx import Document
from docx.enum.table import WD_TABLE_ALIGNMENT
from docx.enum.text import WD_ALIGN_PARAGRAPH, WD_LINE_SPACING
from docx.oxml import OxmlElement
from docx.oxml.ns import qn, nsmap
from docx.shared import Cm, Pt, RGBColor

DOCS_DIR = r"C:\Projects\FieldEventManagementSystem\docs"
OUTPUT = os.path.join(DOCS_DIR, "Описание_WebAgent.docx")
SCREENSHOTS = os.path.join(DOCS_DIR, "screenshots")


def set_run_font(run, name="Times New Roman", size=14, bold=False, italic=False, color=None):
    run.font.name = name
    run._element.rPr.rFonts.set(qn("w:eastAsia"), name)
    run.font.size = Pt(size)
    run.bold = bold
    run.italic = italic
    if color is not None:
        run.font.color.rgb = color


def configure_styles(document):
    normal = document.styles["Normal"]
    normal.font.name = "Times New Roman"
    normal.font.size = Pt(14)
    normal._element.rPr.rFonts.set(qn("w:eastAsia"), "Times New Roman")
    pf = normal.paragraph_format
    pf.line_spacing_rule = WD_LINE_SPACING.ONE_POINT_FIVE
    pf.space_after = Pt(6)
    pf.first_line_indent = Cm(1.25)

    for style_name, size, space_before, space_after, indent in [
        ("Heading 1", 16, 18, 8, 0),
        ("Heading 2", 14, 14, 6, 0),
        ("Heading 3", 14, 10, 4, 0),
    ]:
        style = document.styles[style_name]
        style.font.name = "Times New Roman"
        style.font.size = Pt(size)
        style.font.bold = True
        style.font.color.rgb = RGBColor(0x1F, 0x3A, 0x5F)
        style._element.rPr.rFonts.set(qn("w:eastAsia"), "Times New Roman")
        style.paragraph_format.first_line_indent = Cm(indent)
        style.paragraph_format.space_before = Pt(space_before)
        style.paragraph_format.space_after = Pt(space_after)
        style.paragraph_format.line_spacing = 1.15


def set_margins(document):
    for section in document.sections:
        section.top_margin = Cm(2)
        section.bottom_margin = Cm(2)
        section.left_margin = Cm(2.5)
        section.right_margin = Cm(1.5)
        section.page_width = Cm(21.0)
        section.page_height = Cm(29.7)


def add_page_number(document):
    footer = document.sections[0].footer
    footer.is_linked_to_previous = False
    paragraph = footer.paragraphs[0]
    paragraph.alignment = WD_ALIGN_PARAGRAPH.CENTER
    run = paragraph.add_run("Field Event Management System  ·  WebAgent  ·  ")
    set_run_font(run, size=10, color=RGBColor(0x66, 0x66, 0x66))

    fld_char_begin = OxmlElement("w:fldChar")
    fld_char_begin.set(qn("w:fldCharType"), "begin")
    instr = OxmlElement("w:instrText")
    instr.set(qn("xml:space"), "preserve")
    instr.text = " PAGE "
    fld_char_end = OxmlElement("w:fldChar")
    fld_char_end.set(qn("w:fldCharType"), "end")

    run2 = paragraph.add_run()
    set_run_font(run2, size=10, color=RGBColor(0x66, 0x66, 0x66))
    run2._r.append(fld_char_begin)
    run2._r.append(instr)
    run2._r.append(fld_char_end)


def add_paragraph(document, text, *, bold=False, italic=False, align="justify", first_indent=True, space_after=6, size=14):
    p = document.add_paragraph()
    if align == "justify":
        p.alignment = WD_ALIGN_PARAGRAPH.JUSTIFY
    elif align == "center":
        p.alignment = WD_ALIGN_PARAGRAPH.CENTER
    elif align == "left":
        p.alignment = WD_ALIGN_PARAGRAPH.LEFT
    p.paragraph_format.line_spacing_rule = WD_LINE_SPACING.ONE_POINT_FIVE
    p.paragraph_format.space_after = Pt(space_after)
    p.paragraph_format.first_line_indent = Cm(1.25) if first_indent else Cm(0)
    run = p.add_run(text)
    set_run_font(run, size=size, bold=bold, italic=italic)
    return p


def add_heading(document, text, level=1):
    document.add_heading(text, level=level)


def add_bullet(document, text, level=0):
    p = document.add_paragraph(style="List Bullet")
    p.clear()
    p.paragraph_format.left_indent = Cm(1.5 + level * 0.75)
    p.paragraph_format.first_line_indent = Cm(0)
    p.paragraph_format.line_spacing_rule = WD_LINE_SPACING.ONE_POINT_FIVE
    p.paragraph_format.space_after = Pt(3)
    run = p.add_run(text)
    set_run_font(run, size=14)
    return p


def shade_cell(cell, hex_color):
    tc_pr = cell._tc.get_or_add_tcPr()
    shd = OxmlElement("w:shd")
    shd.set(qn("w:fill"), hex_color)
    shd.set(qn("w:val"), "clear")
    tc_pr.append(shd)


def set_cell_border(cell):
    tc = cell._tc
    tc_pr = tc.get_or_add_tcPr()
    tc_borders = OxmlElement("w:tcBorders")
    for edge in ("top", "left", "bottom", "right"):
        element = OxmlElement(f"w:{edge}")
        element.set(qn("w:val"), "single")
        element.set(qn("w:sz"), "4")
        element.set(qn("w:space"), "0")
        element.set(qn("w:color"), "1F3A5F")
        tc_borders.append(element)
    tc_pr.append(tc_borders)


def fill_cell(cell, text, *, bold=False, header=False, size=11):
    cell.text = ""
    p = cell.paragraphs[0]
    p.alignment = WD_ALIGN_PARAGRAPH.LEFT
    p.paragraph_format.first_line_indent = Cm(0)
    p.paragraph_format.space_after = Pt(0)
    p.paragraph_format.line_spacing = 1.15
    run = p.add_run(text)
    set_run_font(run, size=size, bold=bold or header, color=RGBColor(0xFF, 0xFF, 0xFF) if header else None)
    if header:
        shade_cell(cell, "1F3A5F")
    set_cell_border(cell)


def add_table(document, headers, rows, col_widths=None):
    table = document.add_table(rows=1 + len(rows), cols=len(headers))
    table.alignment = WD_TABLE_ALIGNMENT.CENTER
    table.autofit = True
    for i, header in enumerate(headers):
        fill_cell(table.rows[0].cells[i], header, header=True, size=11)
    for r, row in enumerate(rows, start=1):
        for c, value in enumerate(row):
            fill_cell(table.rows[r].cells[c], value, size=11)
    if col_widths:
        for row in table.rows:
            for i, width in enumerate(col_widths):
                row.cells[i].width = Cm(width)
    document.add_paragraph()


def add_caption(document, text):
    p = document.add_paragraph()
    p.alignment = WD_ALIGN_PARAGRAPH.CENTER
    p.paragraph_format.first_line_indent = Cm(0)
    p.paragraph_format.space_before = Pt(0)
    p.paragraph_format.space_after = Pt(10)
    run = p.add_run(text)
    set_run_font(run, size=12, italic=True, color=RGBColor(0x44, 0x44, 0x44))


def add_figure(document, filename, caption, width_cm=16.0):
    path = os.path.join(SCREENSHOTS, filename)
    p = document.add_paragraph()
    p.alignment = WD_ALIGN_PARAGRAPH.CENTER
    p.paragraph_format.first_line_indent = Cm(0)
    p.paragraph_format.space_before = Pt(8)
    p.paragraph_format.space_after = Pt(4)
    run = p.add_run()
    run.add_picture(path, width=Cm(width_cm))
    add_caption(document, caption)


def build():
    document = Document()
    configure_styles(document)
    set_margins(document)
    add_page_number(document)

    title = document.add_paragraph()
    title.alignment = WD_ALIGN_PARAGRAPH.CENTER
    title.paragraph_format.first_line_indent = Cm(0)
    title.paragraph_format.space_after = Pt(4)
    run = title.add_run("Field Event Management System")
    set_run_font(run, size=18, bold=True, color=RGBColor(0x1F, 0x3A, 0x5F))

    subtitle = document.add_paragraph()
    subtitle.alignment = WD_ALIGN_PARAGRAPH.CENTER
    subtitle.paragraph_format.first_line_indent = Cm(0)
    subtitle.paragraph_format.space_after = Pt(4)
    run = subtitle.add_run("Центральный Agent — слушатель событий")
    set_run_font(run, size=20, bold=True, color=RGBColor(0x1F, 0x3A, 0x5F))

    cap = document.add_paragraph()
    cap.alignment = WD_ALIGN_PARAGRAPH.CENTER
    cap.paragraph_format.first_line_indent = Cm(0)
    cap.paragraph_format.space_after = Pt(18)
    run = cap.add_run("Подробное описание компонента WebAgent:\nархитектура, обоснование выбора, связь с центральным сервером,\nаутентификация источников и обеспечение сохранности событий")
    set_run_font(run, size=13, italic=True)

    add_heading(document, "1. Назначение компонента", 1)
    add_paragraph(
        document,
        "WebAgent — самостоятельный сервисный компонент системы Field Event Management System. "
        "Он непрерывно работает в фоне как отдельный процесс ASP.NET Core и выполняет роль центрального слушателя событий: "
        "принимает сообщения о происшествиях из множества внешних источников, проверяет, что источник зарегистрирован, "
        "обогащает событие координатами при необходимости, гарантированно сохраняет его и передаёт на центральный сервер (BackendApplication).",
    )
    add_paragraph(
        document,
        "Компонент не является частью пользовательского интерфейса диспетчера или полевого оператора. "
        "Его зона ответственности заканчивается в момент, когда событие стало устойчивым (записано в базу и/или поставлено в надёжную очередь) "
        "и доставлено на центральный сервер. Дальнейшая работа с событием — назначение оператора, смена статуса, заявки на взятие события — "
        "относится к Backend и панелям управления.",
    )
    add_paragraph(
        document,
        "Назначение Agent проявляется в конвейере одного события. Источник вызывает POST /api/Events/NewEvent. "
        "WebAgent требует SignalDescription и локацию (координаты или адрес): без описания или без локации — 400 и запись в лог. "
        "Затем проверяет SourceId по каталогу EventSources (незарегистрированный источник получает 403, факт пишется в лог). "
        "После этого событию назначаются EventId и время UTC, команда StartNewEventCommand "
        "ставится в локальную очередь NServiceBus, источнику сразу возвращается 200. Дальше работает сага NewEventSaga: "
        "если координат нет, адрес геокодируется через Nominatim (GeocodeAddressCommand); если координаты уже переданы, этот шаг пропускается. "
        "После появления координат три действия идут параллельно: запись в EventMessages со статусом Received и приоритетом Normal, "
        "HTTPS-вызов центрального сервера с заголовком X-Api-Key и письма всем активным диспетчерам (менеджерам) с адресом электронной почты. "
        "Успешный ответ Backend порождает NewEventSubmittedCommand, сага завершается.",
    )
    add_paragraph(
        document,
        "Геокодирование стоит первым намеренно: и база, и сервер, и письмо диспетчеру должны оперировать уже полными координатами. "
        "Параллельность трёх последующих веток сокращает время до появления события в панели и до письма, "
        "не связывая успех одной ветки с другой. Именно эта последовательность делает WebAgent слушателем, а не синхронным прокси: "
        "источник не ждёт Backend, а событие уже находится в надёжной обработке.",
    )

    add_heading(document, "2. Место WebAgent в системе", 1)
    add_paragraph(
        document,
        "Система разделена на три контура, которые можно развивать независимо:",
    )
    add_bullet(document, "Источники событий (веб-форма, иные внешние системы) — сообщают о происшествии по единому HTTP-контракту.")
    add_bullet(document, "WebAgent — приём, идентификация источника, обогащение, локальная надёжная обработка, уведомление диспетчеров, передача на сервер.")
    add_bullet(document, "BackendApplication — центральный сервер: панели менеджера и полевого оператора, JWT-аутентификация сотрудников, предметная логика события.")
    add_paragraph(
        document,
        "WebAgent и Backend используют общую бизнес-базу FieldEventManagementSystemDB (события, источники, сотрудники) "
        "и отдельную транспортную базу FieldEventManagementSystemTransportDB для очередей NServiceBus. "
        "Такое разделение позволяет Agent переживать недоступность HTTP-API Backend, не теряя входящие события.",
    )

    add_table(
        document,
        ["Контур", "Компонент", "Главная обязанность"],
        [
            ["Внешний мир", "Источники (Web, Other, …)", "Сообщить о событии по контракту NewEvent"],
            ["Слушатель", "WebAgent", "Принять, проверить, обогатить, сохранить, доставить"],
            ["Центральный сервер", "BackendApplication", "Операционная работа с событием и персоналом"],
            ["Данные", "SQL Server", "Каталог источников, события, транспорт очередей"],
        ],
        col_widths=[4.0, 5.5, 7.5],
    )
    add_caption(document, "Таблица 1. Границы контуров системы")

    add_heading(document, "3. Архитектура Agent: открытая модель и обоснование", 1)
    add_paragraph(
        document,
        "Задание намеренно оставляет архитектуру Agent открытой. Выбор сделан так, чтобы способ реализации "
        "можно было заменить по краям (вход, выход, хранение), не переписывая ядро обработки. "
        "Итоговая архитектура — гибрид: HTTP-адаптер на входе, локальная командная шина с сагой внутри, "
        "явный исходящий канал на центральный сервер.",
    )

    add_heading(document, "3.1. Слои и модули", 2)
    add_paragraph(
        document,
        "WebAgent собран как набор проектов с односторонними зависимостями. Это решение в пользу сопровождения: "
        "контракт входа не знает про SQL, сага не знает про ASP.NET, хост не содержит предметной логики.",
    )
    add_table(
        document,
        ["Проект", "Роль"],
        [
            ["WebAgent", "Хост: Program.cs, конфигурация, запуск Kestrel / IIS, лицензия NServiceBus"],
            ["WebAgent.ApplicationModel", "HTTP API, DI, health checks, политика повторов, подключение шины"],
            ["WebAgent.ServiceModel", "Контракты: NewEventRequest, EventSourceResponse, команды саги"],
            ["WebAgent.ServiceModel.Implementation", "Сага, обработчики, геокодирование, постановка в очередь"],
            ["WebAgent.Tests", "xUnit: контроллеры, сага, обработчики, каталог источников, режимы Hosting"],
            ["DataManagement.EntityModel(.Implementation)", "EF Core, таблица EventSources / EventMessages"],
            ["Notification.Mail", "SendMailCommand, MailKit SMTP; без настроек — DisabledMailSender, хост жив"],
            ["Options", "Настройки Hosting.Mode, Backend, Nominatim, ServiceBus, Mail, SqlConnection"],
        ],
        col_widths=[7.5, 9.5],
    )
    add_caption(document, "Таблица 2. Модульная структура WebAgent")

    add_heading(document, "3.2. Порты компонента", 2)
    add_paragraph(
        document,
        "Архитектура сознательно описана через порты. Именно это делает её расширяемой: новый канал связи "
        "подключается как ещё один адаптер, а не как новое «ядро».",
    )
    add_bullet(document, "Входящий порт. HTTPS API: POST /api/Events/NewEvent (приём события) и GET /api/EventSources (каталог допущенных источников). Любой клиент, умеющий JSON, становится поставщиком или читателем каталога.")
    add_bullet(document, "Внутренний порт надёжности. Локальный endpoint NServiceBus (SQL Server transport + SQL persistence). Команды обрабатываются асинхронно, с повторами и сагой.")
    add_bullet(document, "Исходящий порт к серверу. HTTPS POST /api/EventsReader/NewEvent с заголовком X-Api-Key. Контракт узкий и версионируется отдельно от внутренних команд Agent.")
    add_bullet(document, "Исходящий порт к диспетчерам. NotifyDispatchersCommand выбирает адресатов, SendMailCommand уходит в ту же SQL-очередь, MailSender отправляет письмо через SMTP Gmail (MailKit). Подробно — §8.")
    add_paragraph(
        document,
        "Благодаря этой схеме вход (как источники «достучались» до Agent) отделён от выхода (как Agent доставляет событие на сервер). "
        "Можно сменить способ доставки на сервер, не меняя контракт для источников, и наоборот.",
    )

    add_heading(document, "3.3. Почему такая архитектура обеспечивает расширяемость, надёжность и сопровождение", 2)
    add_paragraph(
        document,
        "Расширяемость. Новый физический канал (телефонный шлюз, почтовый робот, WhatsApp-коннектор) не требует изменения саги. "
        "Достаточно тонкого адаптера, который приводит сообщение к NewEventRequest, и записи в каталоге EventSources. "
        "Новый шаг обработки (например, антиспам или классификация приоритета) добавляется командой в сагу, не трогая контроллер.",
    )
    add_paragraph(
        document,
        "Надёжность. HTTP-запрос источника завершается сразу после постановки команды StartNewEventCommand в локальную очередь. "
        "Почта при старте необязательна (уведомления отключаются, слушатель жив); SQL Server обязателен, но отсутствующий каталог создаётся (§13). "
        "Дальнейшие шаги — геокодирование, запись в БД, вызов Backend, письма — выполняются шиной с политикой повторов. "
        "Недоступность центрального сервера не приводит к потере события: команда SubmitNewEventCommand остаётся в транспортной базе "
        "и повторяется, а параллельная PersistNewEventCommand уже сохраняет событие в EventMessages.",
    )
    add_paragraph(
        document,
        "Сопровождение. Слои позволяют читать систему сверху вниз: контракт → сага → обработчик. "
        "Логи Serilog пишутся в logs/webagent-.log. Health checks (/health, /health-ui) показывают процесс, SQL, диск, память и сеть. "
        "Режим работы (Test или Production) задаётся в appsettings.json. Swagger и OpenAPI включаются только в Test, "
        "чтобы в продакшене не светить контракт наружу. Поведение Agent зафиксировано проектом xUnit "
        "(FieldEventManagementSystem.WebAgent.Tests): регрессии в приёме, саге и доставке ловятся без запуска IIS."
    )

    add_heading(document, "4. Рассмотренные технологические альтернативы реализации Agent", 1)
    add_paragraph(
        document,
        "Ниже — не абстрактный перечень «технологий вообще», а реально сопоставленные способы построить именно слушателя событий "
        "в условиях уже выбранного стека системы (.NET, SQL Server, Backend как HTTP API).",
    )

    add_heading(document, "4.1. Альтернатива A. Синхронный ASP.NET Core без внутренней очереди", 2)
    add_paragraph(
        document,
        "Контроллер принимает событие и сразу, в том же запросе, вызывает Backend, пишет в БД и отправляет почту. "
        "Преимущества: минимум движущихся частей, проще отладка, нет NServiceBus. "
        "Недостатки, из-за которых вариант отвергнут: источник вынужден ждать геокодирование и Backend; "
        "таймаут или 5xx центрального сервера означает отказ клиенту и риск потерять событие; "
        "повторы пришлось бы писать вручную; параллельные ветки (БД, сервер, почта) нельзя изолировать по политике отказов. "
        "Такой Agent не является надёжным фоновым слушателем — он тонкий прокси.",
    )

    add_heading(document, "4.2. Альтернатива B. Worker Service и брокер сообщений (RabbitMQ / Azure Service Bus) как единственный вход", 2)
    add_paragraph(
        document,
        "Agent — фоновый Windows Service / .NET Worker, источники публикуют сообщения напрямую в брокер. "
        "Преимущества: изначально асинхронный контракт, хорошая нагрузка, привычная для интеграций «шина предприятия». "
        "Недостатки: разнородные источники (веб-страница, внешняя форма, простой скрипт) гораздо охотнее отдают HTTPS JSON, "
        "чем поднимают AMQP-клиента; появляется отдельный инфраструктурный узел, которого в проекте нет; "
        "центральный сервер уже построен как REST API для Angular, и второй протокол на входе системы усложняет сопровождение. "
        "Вариант хорош как внутренний транспорт, но плох как универсальный фасад для «множества источников».",
    )

    add_heading(document, "4.3. Итоговый выбор. ASP.NET Core 10 + NServiceBus (SQL Server transport)", 2)
    add_paragraph(
        document,
        "Выбран гибрид, который берёт сильные стороны обеих альтернатив и отбрасывает их слабые стороны. "
        "Kestrel / IIS даёт всегда включённый HTTP-слушатель — так Agent доступен внешнему миру. "
        "NServiceBus внутри процесса даёт долгоживущую обработку, сагу и повторы — так Agent остаётся фоновым надёжным сервисом. "
        "Транспорт и persistence — Microsoft SQL Server, тот же класс инфраструктуры, что и бизнес-база. "
        "Не нужен отдельный RabbitMQ, при этом очередь и состояние саги переживают перезапуск процесса.",
    )
    add_paragraph(
        document,
        "Почему SQL-транспорт, а не RabbitMQ внутри гибрида. В проекте уже есть SQL Server; "
        "оператор системы — не DevOps-команда с кластером брокеров. Сообщения StartNewEventCommand, "
        "SubmitNewEventCommand, PersistNewEventCommand, SendMailCommand хранятся в FieldEventManagementSystemTransportDB. "
        "Это сознательный обмен: ниже пиковая пропускная способность, зато выше операционная простота и меньше подвижных частей. "
        "Для контура полевых событий (единицы–десятки сообщений в минуту) этого достаточно.",
    )
    add_table(
        document,
        ["Критерий", "A. Только HTTP", "B. Только брокер", "Выбрано: HTTP + NServiceBus/SQL"],
        [
            ["Доступность для источников", "Высокая", "Низкая для простых клиентов", "Высокая (HTTP JSON)"],
            ["Потеря события при падении Backend", "Высокий риск", "Низкий", "Низкий (очередь + повторы)"],
            ["Фоновая обработка", "Нет", "Да", "Да (сага и handlers)"],
            ["Инфраструктура", "Минимальная", "Брокер отдельно", "Уже имеющийся SQL Server"],
            ["Сопровождение", "Просто, но хрупко", "Сложнее", "Слои + логи + health checks"],
        ],
        col_widths=[3.5, 3.8, 3.8, 5.9],
    )
    add_caption(document, "Таблица 3. Сравнение альтернатив реализации Agent")

    add_heading(document, "5. Как Agent доступен внешнему миру", 1)
    add_paragraph(
        document,
        "Внешний мир видит WebAgent как HTTPS API. Приём событий унифицирован одним ресурсом — это принципиальное решение, "
        "а не недоделка: стоимость каждого нового источника остаётся низкой. Рядом с приёмом опубликован только каталог источников, "
        "чтобы клиент мог узнать допустимые SourceId, не заглядывая в базу.",
    )
    add_paragraph(
        document,
        "Прикладной процесс слушает HTTP (профиль http, https либо IIS Express) и работает непрерывно: "
        "остановки нет «между событиями», слушатель активен, пока жив хост. Открытые прикладные ресурсы:",
    )
    add_bullet(document, "POST /api/Events/NewEvent — принять событие (EventsController).")
    add_bullet(document, "GET /api/EventSources — вернуть список зарегистрированных источников (EventSourcesController).")
    add_bullet(document, "GET /health и /health-ui — живость процесса и зависимости (в обоих режимах).")
    add_bullet(document, "/swagger и OpenAPI — только в режиме Test (см. §6).")

    add_heading(document, "5.1. Приём события", 2)
    add_paragraph(
        document,
        "Метод и адрес: POST /api/Events/NewEvent. Тело запроса — JSON.",
    )
    add_paragraph(document, "Контракт входящего сообщения:", first_indent=True)
    add_bullet(document, "SourceId (Guid) — обязательный идентификатор источника, выданный при регистрации.")
    add_bullet(document, "SignalDescription (string, обязательно) — текст происшествия; используется и как заголовок, и как описание. Пустое или отсутствующее значение — 400 Bad Request и запись в лог.")
    add_bullet(document, "SignalAddress (string, необязательно) — адрес. Нужен, если нет координат.")
    add_bullet(document, "SignalCoordinates { X, Y } (необязательно) — долгота и широта. Нужны, если нет адреса.")
    add_paragraph(
        document,
        "Правило локации: если нет ни координат, ни адреса — 400 Bad Request и запись в лог "
        "«New event rejected: location is missing». "
        "Это защищает конвейер от «пустых» сигналов, которые нельзя ни показать на карте, ни геокодировать. "
        "Если координаты уже переданы, геокодирование в саге пропускается. Если есть только адрес — "
        "AddressGeocoder обращается к Nominatim (OpenStreetMap) и получает X (долгота) и Y (широта).",
    )
    add_paragraph(
        document,
        "Физические каналы подключаются снаружи этого контракта. Веб-форма шлёт JSON напрямую. "
        "Телефонный или почтовый шлюз, если появится, будет отдельным адаптером: он преобразует звонок или письмо "
        "в тот же POST. Agent при этом не меняется. Именно так «различные источники могут сообщать ему о событиях»: "
        "не через набор разнородных протоколов внутри Agent, а через один устойчивый фасад.",
    )
    add_paragraph(
        document,
        "Ответ источнику. При успешной постановке в очередь — 200 OK. Источник не ждёт Backend, геокодирование и почту. "
        "Неполный или неизвестный сигнал не ставится в очередь. Порядок проверок в EventsController: сначала тело, затем каталог источников.",
    )
    add_table(
        document,
        ["Условие", "HTTP", "Тело ответа", "Запись в лог"],
        [
            [
                "Пустой или отсутствующий SignalDescription",
                "400 Bad Request",
                "SignalDescription is required.",
                "Warning: New event rejected: description is missing. SourceId: {SourceId}",
            ],
            [
                "Нет ни SignalAddress, ни SignalCoordinates",
                "400 Bad Request",
                "Address or coordinates are required.",
                "Warning: New event rejected: location is missing. SourceId: {SourceId}",
            ],
            [
                "SourceId пустой или нет в EventSources",
                "403 Forbidden",
                "Event source is not registered.",
                "Warning: Unregistered event source {SourceId}. Incoming event was rejected.",
            ],
            [
                "Описание, локация и зарегистрированный SourceId",
                "200 OK",
                "(пусто)",
                "Information: New event received…; Queued new event {EventId}…",
            ],
        ],
        col_widths=[4.4, 3.2, 4.2, 5.2],
    )
    add_caption(document, "Таблица 4. Ответы POST /api/Events/NewEvent")
    add_paragraph(
        document,
        "Такое разделение «принять быстро / обработать надёжно» как раз и делает Agent фоновым слушателем, а не синхронным посредником: "
        "400 и 403 отсекают мусор на входе, 200 означает, что команда уже в локальной очереди.",
    )
    add_paragraph(
        document,
        "В режиме Test тот же контракт виден в Swagger UI (рисунок 1): метод POST /api/Events/NewEvent, JSON-тело "
        "sourceId / signalDescription (обязательно) / signalAddress / signalCoordinates. "
        "Успех — 200 OK; без описания или без локации клиент получает 400.",
    )
    add_figure(
        document,
        "swagger-newevent.png",
        "Рисунок 1. Swagger UI: приём события POST /api/Events/NewEvent (режим Test)",
    )

    add_heading(document, "5.2. Каталог источников", 2)
    add_paragraph(
        document,
        "GET /api/EventSources возвращает актуальный список из таблицы EventSources. "
        "Метод QueryService.ListEventSourcesAsync читает каталог без отслеживания изменений (AsNoTracking) и отдаёт DTO EventSourceResponse:",
    )
    add_bullet(document, "Id — выданный источнику GUID (тот же SourceId, который затем передаётся в NewEvent).")
    add_bullet(document, "Name — отображаемое имя (например, «אינטרנט», «אחר»).")
    add_bullet(document, "SourceType — целое из доменного перечисления (WebMessage = 3, Other = 5 и т. д.).")
    add_paragraph(
        document,
        "Список нужен интегратору и клиентскому приложению: перед отправкой события можно запросить, какие источники сейчас допущены, "
        "и не хранить GUID в коде клиента навечно. Добавление строки в EventSources сразу видно в этом API, без выпуска новой версии Agent. "
        "В продакшене каталог по-прежнему доступен — это прикладной контракт, а не отладочная страница.",
    )
    add_paragraph(
        document,
        "Рисунок 2 фиксирует живой ответ GET /api/EventSources: HTTP 200 и два зарегистрированных источника "
        "(Web, SourceType = 3 и Other, SourceType = 5) с теми же GUID, что выданы при регистрации.",
    )
    add_figure(
        document,
        "swagger-eventsources.png",
        "Рисунок 2. Swagger UI: GET /api/EventSources возвращает каталог допущенных источников",
    )

    add_heading(document, "6. Режимы работы Test и Production", 1)
    add_paragraph(
        document,
        "WebAgent работает в одном из двух режимов, который задаётся явно в appsettings.json и не подменяется средой ASPNETCORE_ENVIRONMENT. "
        "Так оператор включает или выключает отладочный контур одной строкой конфигурации, одинаково в IIS Express, Kestrel и на сервере.",
    )
    add_paragraph(document, "Фрагмент конфигурации:", first_indent=True)
    add_paragraph(
        document,
        "\"Hosting\": { \"Mode\": \"Test\" }",
        first_indent=False,
        italic=True,
        align="left",
    )
    add_paragraph(
        document,
        "Допустимы только значения Test и Production (без учёта регистра). "
        "Отсутствие ключа или любое другое значение останавливают запуск с InvalidOperationException — "
        "Agent не стартует «в неизвестном режиме». Выбранный режим пишется в лог при старте: «WebAgent hosting mode: {Mode}».",
    )
    add_table(
        document,
        ["Режим", "Назначение", "Swagger / OpenAPI", "Прикладной API"],
        [
            [
                "Test",
                "Разработка, демонстрация, интеграция нового источника",
                "Включены (/swagger, Swagger UI, MapOpenApi)",
                "Events, EventSources, health",
            ],
            [
                "Production",
                "Боевая эксплуатация слушателя",
                "Не регистрируются и не публикуются",
                "Events, EventSources, health — без изменений",
            ],
        ],
        col_widths=[3.2, 5.2, 4.6, 4.0],
    )
    add_caption(document, "Таблица 5. Различие режимов Hosting:Mode")
    add_paragraph(
        document,
        "Почему Swagger только в Test. Документация контракта полезна интегратору, но в продакшене раскрывает поверхность атаки "
        "и внутреннюю структуру API. Поэтому AddSwagger, AddEndpointsApiExplorer, UseSwagger, UseSwaggerUI и MapOpenApi "
        "вызываются исключительно при Hosting.IsTest. Снимки рисунков 1 и 2 сделаны именно в этом режиме "
        "(Hosting:Mode = Test, адрес /swagger/index.html). Смена режима не требует перекомпиляции: достаточно править appsettings.json "
        "и перезапустить процесс. Сама обработка событий, сага, очередь, запись в БД и вызов Backend от режима не зависят.",
    )

    add_heading(document, "7. Связь между Agent и центральным сервером", 1)
    add_heading(document, "7.1. Выбранный механизм", 2)
    add_paragraph(
        document,
        "Между WebAgent и Backend выбран явный HTTPS REST-вызов: POST api/EventsReader/NewEvent. "
        "Клиент создаётся через IHttpClientFactory с именем Backend, базовым адресом из конфигурации "
        "(в development — https://localhost:44387/) и постоянным заголовком X-Api-Key. "
        "На стороне Backend endpoint защищён схемой аутентификации ApiKey: без верного ключа запрос получает 401, "
        "JWT сотрудника для этого вызова не принимается.",
    )
    add_paragraph(
        document,
        "Тело исходящего сообщения богаче входящего: у события уже есть EventId, нормализованные координаты, адрес, время UTC и SourceId. "
        "То есть Agent не пересылает «сырой сигнал», а передаёт уже подготовленное событие.",
    )

    add_heading(document, "7.2. Почему не общая шина NServiceBus между Agent и Backend", 2)
    add_paragraph(
        document,
        "Это вторая серьёзно рассмотренная альтернатива канала «Agent — сервер». "
        "Технически оба процесса уже используют NServiceBus и одну транспортную базу, и можно было бы отправлять команду "
        "с endpoint WebAgent на endpoint BackendApplication.",
    )
    add_paragraph(
        document,
        "Отказались по границам ответственности. Backend — HTTP-сервер пользовательских панелей. "
        "Его публичный язык — REST и JWT. Если входящие события пойдут второй «чёрной» дорогой (очередь), "
        "у системы появятся два несовместимых контракта на одно и то же действие «создать событие». "
        "Версионирование, тестирование и сопровождение усложнятся. HTTP-контракт EventsReader можно вызвать из теста, "
        "из другого Agent, из отладочного клиента — без знания NServiceBus.",
    )
    add_paragraph(
        document,
        "Кроме того, общая шина размывает границу: Backend начинал бы зависеть от команд Agent (SubmitNewEventCommand и её эволюция). "
        "Сейчас зависимость односторонняя и узкая: JSON DTO + API-ключ. Agent знает адрес сервера, сервер не знает внутренних команд Agent.",
    )

    add_heading(document, "7.3. Почему не gRPC", 2)
    add_paragraph(
        document,
        "gRPC дал бы строгий контракт и меньшие накладные расходы. Для данного контура это лишняя сложность: "
        "частота событий низкая, выигрыш в латентности незаметен, а операторам и интеграторам уже нужен REST "
        "(Swagger, curl, Angular-стек Backend). Повторы при недоступности сервера всё равно необходимы — их даёт NServiceBus вокруг HTTP-вызова, "
        "а не сам gRPC.",
    )

    add_heading(document, "7.4. Преимущества, недостатки и границы ответственности", 2)
    add_paragraph(document, "Преимущества выбранного HTTPS + API key:", first_indent=True)
    add_bullet(document, "Явная граница: Agent — производитель подготовленного события, Backend — приёмник в предметный контур.")
    add_bullet(document, "Аутентификация сервиса отделена от аутентификации людей (JWT панелей).")
    add_bullet(document, "Контракт можно описать OpenAPI, вызвать независимо, заменить реализацию Agent.")
    add_bullet(document, "Firewall и IIS/обратный прокси понимают HTTPS без отдельного порта брокера.")
    add_paragraph(document, "Недостатки и как они закрыты:", first_indent=True)
    add_bullet(document, "HTTP сам по себе не гарантирует доставку. Закрыто локальной очередью и политикой повторов SubmitNewEventCommand (3 отложенных повтора с нарастающей задержкой, плюс немедленные повторы endpoint).")
    add_bullet(document, "Возможны повторные доставки одного EventId. Закрыто идемпотентной записью AddEventMessageIfMissingAsync: и Agent, и Backend вставляют строку, только если её ещё нет.")
    add_bullet(document, "Сервер должен быть доступен по HTTPS. Для development используется локальный Kestrel/IIS; в эксплуатации — обычный URL за reverse proxy.")
    add_paragraph(document, "Граница ответственности:", first_indent=True)
    add_bullet(document, "WebAgent отвечает за то, что сигнал не потерян после приёма: очередь, сага, запись в EventMessages, повтор вызова сервера, письмо диспетчеру.")
    add_bullet(document, "Backend отвечает за то, что событие доступно операционному персоналу, и страхует запись в БД, если Agent не успел или не смог сохранить.")
    add_bullet(document, "Ни одна сторона не выполняет работу другой: Agent не назначает операторов, Backend не регистрирует внешние источники на лету.")

    add_heading(document, "8. Как устроена отправка писем диспетчерам", 1)
    add_paragraph(
        document,
        "Приём события не заканчивается записью в базу и вызовом Backend. Диспетчер может не смотреть в панель в момент сигнала, "
        "поэтому WebAgent параллельно ставит в очередь уведомление по электронной почте. Почтовый контур — третий исходящий порт Agent: "
        "он не ходит на центральный сервер, не зависит от JWT сотрудников и переживает простой Backend. "
        "Ниже — фактическая цепочка от саги до SMTP Gmail, а не общая декларация «система шлёт письма».",
    )

    add_heading(document, "8.1. Почему почта вынесена в отдельную библиотеку и в очередь", 2)
    add_paragraph(
        document,
        "SMTP — медленный и неустойчивый канал: Gmail может ответить 421/454, оборвать TLS, отклонить приложение. "
        "Если бы сага вызывала SmtpClient прямо из NewEventSaga, отказ почты либо ронял бы всю обработку события, "
        "либо заставлял писать собственные повторы рядом с повторами Backend. Поэтому выбран отдельный проект "
        "FieldEventManagementSystem.Notification.Mail. Его подключают и WebAgent, и BackendApplication через AddMailNotification: "
        "одна реализация SMTP, два хоста. Библиотека не знает про события и диспетчеров — она умеет только поставить SendMailCommand "
        "в локальную очередь и отправить MimeMessage.",
    )
    add_paragraph(
        document,
        "Слои внутри библиотеки разделены намеренно:",
    )
    add_bullet(document, "IMailNotificationService / MailNotificationService — фасад для кода, которому нужно «просто послать письмо»: он делает IMessageSession.SendLocal(SendMailCommand) и сразу возвращает управление.")
    add_bullet(document, "SendMailCommand : IMailCommand — транспортное сообщение очереди. Конвенция NServiceBus регистрирует все IMailCommand как команды, поэтому почта едет тем же SQL-транспортом, что и сага.")
    add_bullet(document, "SendMailHandler — обработчик шины: вызывает IMailSender и пишет в лог «Mail sent to {To}. Subject: {Subject}».")
    add_bullet(document, "MailSender — единственное место, где есть MailKit: сборка MimeMessage, ConnectAsync, AuthenticateAsync, SendAsync, DisconnectAsync.")
    add_bullet(document, "DisabledMailSender — заглушка, если SMTP не сконфигурирован: письмо не уходит, в лог пишется предупреждение, исключение не бросается.")
    add_paragraph(
        document,
        "Сага WebAgent не вызывает IMailNotificationService. Она шлёт предметную команду NotifyDispatchersCommand; "
        "уже NotifyDispatchersHandler решает, кому писать, и только потом ставит SendMailCommand. "
        "Так SMTP не протекает в сагу, а выбор адресатов остаётся в предметном слое Agent.",
    )

    add_heading(document, "8.2. Кого система считает адресатом", 2)
    add_paragraph(
        document,
        "Если Mail.IsEnabled = false (нет Host, UserName, Password или порт вне диапазона), обработчик сразу пишет "
        "«Event {EventId}: mail notifications are disabled… Dispatchers will not be emailed» и не ставит SendMailCommand. "
        "Это отключение уведомлений, а не отказ слушателя: событие всё равно принимается. "
        "Когда почта включена, адреса не зашиты в appsettings и не берутся из SourceId. NotifyDispatchersHandler читает сотрудников через "
        "Repository.ListActiveDispatchersAsync: из таблицы Employees выбираются записи с IsActive = true и "
        "EmployeeType = Manager (диспетчер). Полевой оператор (FieldOperator) письмо о новом событии не получает — "
        "ему событие назначает менеджер в панели. Затем отбрасываются строки без адреса или без символа «@»: "
        "некорректный Email не должен ронять SMTP и тратить повторы.",
    )
    add_paragraph(
        document,
        "Если после фильтра никого не осталось, обработчик пишет предупреждение "
        "«Event {EventId}: no active dispatchers with an email address» и завершается без исключения. "
        "Событие при этом уже (или параллельно) сохраняется и уходит на Backend — отсутствие почты не отменяет приём. "
        "В текущем каталоге один активный диспетчер: dispatcher.EventManagement@gmail.com. "
        "Появление второго менеджера с адресом автоматически даёт второе письмо: цикл идёт по списку, на каждого — своя SendMailCommand.",
    )

    add_heading(document, "8.3. Две постановки в очередь вместо одного SMTP-вызова", 2)
    add_paragraph(
        document,
        "Письмо рождается не в контроллере и не в момент ответа 200 источнику. Цепочка такая:",
    )
    add_bullet(document, "После появления координат NewEventSaga.DispatchInParallel ставит параллельно PersistNewEventCommand, SubmitNewEventCommand и NotifyDispatchersCommand. Источник к этому моменту уже получил 200.")
    add_bullet(document, "NotifyDispatchersHandler собирает тему и тело, для каждого диспетчера вызывает context.SendLocal(SendMailCommand). В лог: «Event {EventId}: queueing mail to dispatcher {Name} <{Email}».")
    add_bullet(document, "SendMailHandler забирает команду из SQL-транспорта и вызывает MailSender. Только здесь открывается SMTP-сессия.")
    add_paragraph(
        document,
        "Две очереди нужны по разным причинам отказа. Первая (NotifyDispatchers) зависит от SQL Employees: база жива — список построен. "
        "Вторая (SendMail) зависит от Gmail. Если бы одно сообщение делало и выборку, и SMTP, повтор после сбоя SMTP "
        "снова читал бы диспетчеров и мог отправить дубли тем, кому письмо уже ушло. "
        "Отдельная SendMailCommand на одного получателя изолирует адреса: неверный To у одного менеджера не блокирует письмо другому. "
        "Повтор тоже точечный — NServiceBus повторяет конкретное письмо, а не всю рассылку события.",
    )

    add_heading(document, "8.4. Тема, тело и SMTP Gmail (MailKit)", 2)
    add_paragraph(
        document,
        "Тема: «אירוע חדש במערכת — {Title}»; если заголовка нет — «אירוע חדש במערכת». "
        "Тело — обычный текст (IsHtml = false), на иврите, с уже обогащёнными полями события "
        "и deep link на панель диспетчера:",
    )
    add_bullet(document, "מזהה — EventId;")
    add_bullet(document, "כותרת / תיאור — заголовок и описание;")
    add_bullet(document, "כתובת — адрес;")
    add_bullet(document, "קואורדינטות — долгота X и широта Y после геокодирования;")
    add_bullet(document, "זמן (UTC) — CreatedAt в формате ISO;")
    add_bullet(
        document,
        "לפתיחה ישירה במערכת — {Frontend:PublicUrl}/#/manager/event/{EventId}. "
        "Клик по ссылке в письме открывает Angular на нужном событии (после login, если сессии нет). "
        "Это закрытие требования задания: уведомление при закрытом браузере ведёт прямо на экран.",
    )
    add_paragraph(
        document,
        "Именно поэтому геокодирование стоит до рассылки: диспетчер в письме видит те же координаты, что уйдут в EventMessages и на Backend. "
        "Письмо не HTML и не несёт вложений — это оперативный сигнал «откройте панель», а не отчёт. "
        "Рисунок 4 — реально доставленное письмо: отправитель Field Event Management "
        "(notificator.eventmanagement@gmail.com), тема «אירוע חדש במערכת — event_1000», "
        "в теле EventId, заголовок, описание, адрес «בימין 43 רחובות», координаты и время UTC.",
    )
    add_figure(
        document,
        "dispatcher-mail.png",
        "Рисунок 4. Письмо диспетчеру о новом событии (Gmail, отправитель Field Event Management)",
        width_cm=14.0,
    )
    add_paragraph(
        document,
        "Транспорт — MailKit 5 (MimeKit), не устаревший System.Net.Mail.SmtpClient. MailSender собирает MimeMessage: "
        "From и Sender = MailboxAddress(FromName, UserName), To разбирается по запятой и точке с запятой. "
        "Подключение зависит от порта: 465 — SslOnConnect, иначе при EnableSsl = true — StartTls, иначе открытый канал. "
        "Боевая конфигурация WebAgent: Host = smtp.gmail.com, Port = 587, EnableSsl = true, "
        "UserName = notificator.EventManagement@gmail.com, FromName = «Field Event Management». "
        "Пароль — пароль приложения Google; перед аутентификацией из него вырезаются пробелы (NormalizedPassword), "
        "чтобы типичная запись «xxxx xxxx xxxx xxxx» из appsettings не ломала AUTH. "
        "Сессия короткая: Connect → Authenticate → Send → Disconnect(true). Клиент SmtpClient создаётся на каждое письмо и освобождается, "
        "чтобы не держать TLS к Gmail между сообщениями.",
    )
    add_paragraph(
        document,
        "При старте хоста AddMailNotification читает секцию Mail, но не останавливает процесс, если SMTP не задан. "
        "Нет Host, UserName или Password — либо Port вне 1…65535 — это отключение уведомлений: в лог пишется предупреждение "
        "«Mail notifications are disabled… WebAgent will continue without sending dispatcher email», "
        "регистрируется DisabledMailSender, NotifyDispatchersHandler не ставит SendMailCommand. "
        "Слушатель поднимается: события по-прежнему принимаются, пишутся в базу и уходят на Backend. "
        "Когда SMTP настроен, в лог при старте пишется «Mail notifications enabled» с хостом, портом и учётной записью. "
        "Сводка по старту хоста — §13.",
    )

    add_heading(document, "8.5. Повторы: почта терпеливее, чем вызов Backend", 2)
    add_paragraph(
        document,
        "Политика recoverability в WebAgent смотрит заголовок EnclosedMessageTypes. Для SendMailCommand действует MailRecoverability: "
        "пока DelayedDeliveriesPerformed < Mail:RetryCount (по умолчанию 10), сообщение откладывается на RetrySeconds × (номер попытки) секунд "
        "(10, 20, 30, …, 100 с). Исчерпав лимит, команда уходит в error queue NServiceBus — письмо не пропадает бесследно. "
        "Поверх этого остаются немедленные повторы endpoint (ImmediateRetries = 3) на короткий сбой сокета.",
    )
    add_paragraph(
        document,
        "SubmitNewEventCommand и PersistNewEventCommand получают только 3 отложенных повтора. Почта намеренно терпеливее: "
        "Gmail и сеть до него капризнее, чем локальный SQL и соседний Backend, а опоздание письма на минуты приемлемо, "
        "тогда как тройной отказ записи события уже повод разбирать инцидент. "
        "Сага при этом не ждёт SendMailHandler и не завершается по факту отправки письма: MarkAsComplete срабатывает на NewEventSubmittedCommand "
        "(успех Backend). Отказ SMTP не откатывает Persist и не мешает повторять Submit. Обратное тоже верно: пока Backend лежит, "
        "диспетчер всё равно получает письмо с EventId, адресом и координатами и может открыть панель, когда сервер поднимется.",
    )
    add_table(
        document,
        ["Шаг", "Где выполняется", "Что страхует отказ"],
        [
            [
                "Mail не сконфигурирован",
                "AddMailNotification / DisabledMailSender",
                "Хост стартует; warning в лог; письма не ставятся (§13)",
            ],
            [
                "NotifyDispatchersCommand",
                "Сага → локальная очередь",
                "SQL-транспорт; параллельно persist и submit",
            ],
            [
                "Выборка Manager + Email с «@»",
                "NotifyDispatchersHandler / Employees",
                "Пустой список — warning, без исключения",
            ],
            [
                "SendMailCommand на каждого",
                "SendLocal, отдельное сообщение",
                "Изоляция адресатов, точечный повтор",
            ],
            [
                "SMTP smtp.gmail.com:587 STARTTLS",
                "SendMailHandler → MailSender / MailKit",
                "10 отложенных повторов + 3 немедленных, затем error queue",
            ],
        ],
        col_widths=[5.0, 5.5, 6.5],
    )
    add_caption(document, "Таблица 6. Конвейер отправки письма диспетчеру")

    add_heading(document, "9. Аутентификация каждого источника, сообщающего о событии", 1)
    add_paragraph(
        document,
        "Источники не являются сотрудниками системы и не получают JWT. Для них выбран другой, более простой и управляемый механизм: "
        "предварительная регистрация и предъявление выданного идентификатора SourceId.",
    )
    add_paragraph(
        document,
        "Каждому источнику при включении в систему выдаётся уникальный GUID. Он заносится в таблицу EventSources вместе с именем и типом "
        "(SourceType). Дальше источник обязан передавать этот идентификатор в каждом POST /api/Events/NewEvent. "
        "WebAgent до постановки команды в очередь вызывает EnsureSourceIsRegisteredAsync: пустой GUID или отсутствие строки в каталоге "
        "приводит к EventSourceNotRegisteredException, ответу 403 и записи в лог "
        "«Unregistered event source {SourceId}. Incoming event was rejected.»",
    )
    add_paragraph(
        document,
        "Смысл механизма. SourceId — выданная учётная запись источника (capability token). "
        "Его нельзя угадать разумным перебором (128-битный GUID). Знание идентификатора доказывает, что вызывающая сторона "
        "была допущена администратором системы. Каталог можно отозвать: удаление или замена записи немедленно закрывает вход, "
        "без перекомпиляции Agent. Разные источники не разделяют один ключ Agent–Backend: ключ X-Api-Key защищает только канал до сервера, "
        "а SourceId разделяет внешние поставщики между собой.",
    )
    add_paragraph(
        document,
        "Почему не логин/пароль источника и не клиентский сертификат на первом этапе. "
        "Источники разнородны и часто представляют собой простую форму или скрипт. "
        "Регистрационный GUID в HTTPS-теле — минимальный барьер, который уже отсекает случайный мусор и неизвестные системы, "
        "и при этом не требует от источника OAuth-клиента. Канал до Agent в эксплуатации предполагается HTTPS "
        "(UseHttpsRedirection), поэтому идентификатор не уходит открытым текстом.",
    )
    add_paragraph(
        document,
        "Текущий каталог содержит два допущенных источника — этого достаточно, чтобы показать модель, и не фиксирует её навсегда:",
    )
    add_table(
        document,
        ["SourceId", "Имя", "SourceType", "Назначение"],
        [
            ["DCBE6324-F278-4623-A23F-A8C90E84697F", "אינטרנט (Web)", "WebMessage (3)", "События с интернет-формы"],
            ["2C7FBDE9-EAB8-44F4-B496-BA4F7865E7C6", "אחר (Other)", "Other (5)", "Прочие допущенные каналы"],
        ],
        col_widths=[5.8, 3.6, 3.6, 4.0],
    )
    add_caption(document, "Таблица 7. Зарегистрированные источники")
    add_paragraph(
        document,
        "Перечисление SourceType в доменной модели уже содержит PhoneMessage, Email, WebMessage, WhatsappMessage, Other. "
        "То есть модель источника шире, чем текущий состав каталога: телефон, почта и WhatsApp подключаются записью в EventSources "
        "и, при необходимости, внешним адаптером, без смены протокола Agent.",
    )

    add_heading(document, "10. Что происходит, когда центральный сервер недоступен", 1)
    add_paragraph(
        document,
        "Требование «событие не теряется» закрыто несколькими независимыми контурами, а не одним try/catch вокруг HTTP.",
    )

    add_heading(document, "10.1. Приём не зависит от Backend", 2)
    add_paragraph(
        document,
        "Контроллер после проверки SignalDescription, локации и SourceId вызывает IMessageSession.SendLocal(StartNewEventCommand) "
        "и сразу отвечает 200. Неполное тело уже отсечено 400, неизвестный источник — 403. "
        "Команда попадает в SQL-транспорт NServiceBus. Если в этот момент Backend лежит, "
        "источник об этом не узнаёт — и это правильное поведение слушателя: внешний канал не должен быть связан с внутренним сбоем сервера.",
    )

    add_heading(document, "10.2. Сага продолжает работу локально", 2)
    add_paragraph(
        document,
        "NewEventSaga стартует по StartNewEventCommand. Сначала при необходимости выполняется геокодирование. "
        "Затем три команды уходят параллельно: PersistNewEventCommand, SubmitNewEventCommand, NotifyDispatchersCommand. "
        "Падение Submit (вызов Backend) не отменяет Persist и почту: NotifyDispatchersCommand и SendMailCommand живут в той же транспортной базе "
        "и обрабатываются своей политикой повторов (§8). Состояние саги хранится SQL persistence; "
        "перезапуск WebAgent не теряет незавершённую обработку.",
    )

    add_heading(document, "10.3. Политика повторов именно для доставки на сервер", 2)
    add_paragraph(
        document,
        "SubmitNewEventHandler делает POST на Backend и вызывает EnsureSuccessStatusCode. "
        "Любая недоступность (соединение, 5xx, 401 после смены ключа) — это исключение обработчика. "
        "Пользовательская recoverability policy назначает SubmitNewEventCommand и PersistNewEventCommand "
        "три отложенных повтора с нарастающей паузой (10, 20, 30 секунд при стандартных настройках ServiceBus:DelayedRetrySeconds = 10), "
        "плюс немедленные повторы endpoint (ImmediateRetries = 3). Почта диспетчерам имеет отдельную, более длинную политику — "
        "10 отложенных повторов SendMailCommand (см. §8.5). "
        "Исчерпав попытки, сообщение уходит в error queue NServiceBus, откуда его можно повторно инициировать, а не «тихо забыть».",
    )

    add_heading(document, "10.4. Событие уже есть в базе до ответа сервера", 2)
    add_paragraph(
        document,
        "Параллельная ветка PersistNewEventHandler пишет строку в EventMessages со статусом Received. "
        "Панели Backend читают эту же таблицу. Даже если HTTP-вызов к EventsReader не прошёл, диспетчер может увидеть событие, "
        "потому что данные уже в общей БД. Когда сервер поднимается, повтор Submit либо вставляет ничего (событие уже есть), "
        "либо догоняет запись, если persist в Agent тоже не успел. Идемпотентность по EventId исключает дубли.",
    )

    add_heading(document, "10.5. Страховка на стороне сервера", 2)
    add_paragraph(
        document,
        "Backend при приёме NewEvent вызывает тот же AddEventMessageIfMissingAsync. "
        "Если Agent сохранил — сервер отвечает 200 и пишет в лог, что вставка пропущена. "
        "Если Agent не сохранил (сбой SQL в момент persist) — сервер сохраняет сам. "
        "Две стороны не спорят, кто «хозяин» строки: хозяин — первичный ключ EventId.",
    )
    add_paragraph(
        document,
        "Итог для недоступного сервера: источник получил 200, событие стоит в очереди и/или в EventMessages, "
        "диспетчеры получают письмо, вызов сервера будет повторён, дубля не будет. Потеря возможна только при одновременной гибели "
        "и SQL (бизнес + транспорт), то есть при отказе хранилища, а не при отказе центрального HTTP-API.",
    )

    add_heading(document, "11. Как легко подключить новый источник", 1)
    add_paragraph(
        document,
        "Подключение нового источника спроектировано как операция конфигурации, а не разработки Agent.",
    )
    add_paragraph(document, "Шаги:", first_indent=True)
    add_bullet(document, "Выбрать SourceType (существующий PhoneMessage, Email, WhatsappMessage, Other или новый элемент перечисления, если появился принципиально другой класс канала).")
    add_bullet(document, "Выдать источнику новый GUID и добавить строку в EventSources (Id, Name, SourceType). Уникальный индекс IX_EventSources_SourceType не даёт завести два источника одного типа без решения, как их различать.")
    add_bullet(document, "Сообщить внешней системе этот SourceId и URL POST /api/Events/NewEvent. Клиент может сам получить актуальный список через GET /api/EventSources.")
    add_bullet(document, "Если канал «не умеет HTTP» — написать тонкий адаптер вне Agent (шлюз почты, бот WhatsApp), который формирует тот же JSON.")
    add_paragraph(
        document,
        "Чего делать не нужно: менять EventsController, EventSourcesController, сагу, контракт Backend, политику повторов. "
        "EnsureSourceIsRegisteredAsync начнёт принимать новый Id на следующем запросе, а GET /api/EventSources сразу вернёт новую строку. "
        "Именно поэтому каталог источников вынесен в базу, а не зашит в код слушателя.",
    )
    add_paragraph(
        document,
        "Пример. Сегодня интернет-форма использует WebMessage. Завтра появляется WhatsApp-бот: "
        "в каталог добавляется источник с SourceType = WhatsappMessage, бот шлёт SourceId, описание и адрес или координаты. "
        "Сага геокодирует, сохраняет, уведомляет диспетчеров и вызывает Backend тем же путём.",
    )

    add_heading(document, "12. Конвейер обработки одного события", 1)
    add_paragraph(
        document,
        "Ниже — фактическая последовательность, которая связывает все решения воедино.",
    )
    add_bullet(document, "Источник POST /api/Events/NewEvent.")
    add_bullet(document, "Проверка SignalDescription: пусто — 400 и лог.")
    add_bullet(document, "Проверка локации (координаты или адрес): нет ни того ни другого — 400 и лог.")
    add_bullet(document, "Проверка SourceId по EventSources. Незарегистрированный — 403 и лог.")
    add_bullet(document, "Назначение EventId = new Guid, CreatedAt = UTC, SendLocal(StartNewEventCommand), ответ 200.")
    add_bullet(document, "NewEventSaga: если нет X/Y — GeocodeAddressCommand (Nominatim); иначе сразу диспетчеризация.")
    add_bullet(document, "Параллельно: запись EventMessages (Received, Normal); HTTPS к Backend с X-Api-Key; NotifyDispatchersCommand → по одному SendMailCommand на каждого активного менеджера с Email (SMTP Gmail, §8).")
    add_bullet(document, "Успешный ответ Backend → NewEventSubmittedCommand → сага завершается.")
    add_paragraph(
        document,
        "Геокодирование стоит первым намеренно: и база, и сервер, и письмо диспетчеру должны оперировать уже полными координатами. "
        "Параллельность трёх последующих веток сокращает время до появления события в панели и до письма, "
        "не связывая успех одной ветки с другой.",
    )

    add_heading(document, "13. Политика старта хоста", 1)
    add_paragraph(
        document,
        "При запуске WebAgent различает необязательные каналы и обязательное хранилище. "
        "Иначе либо процесс падает из‑за Gmail, либо поднимается «глухой» слушатель без очереди. "
        "Поведение задано явно и пишется в logs/webagent-.log.",
    )
    add_heading(document, "13.1. Почта необязательна: хост стартует, уведомления отключаются", 2)
    add_paragraph(
        document,
        "AddMailNotification читает секцию Mail и не бросает исключение, если нет Host, UserName, Password "
        "или Port вне 1…65535. Mail.IsEnabled = false, в DI регистрируется DisabledMailSender. "
        "При старте в лог: «Mail notifications are disabled. {Reason} WebAgent will continue without sending dispatcher email». "
        "NotifyDispatchersHandler и MailNotificationService не ставят SendMailCommand. "
        "Приём событий, запись в EventMessages и вызов Backend продолжаются. "
        "Когда SMTP задан полностью, в лог: «Mail notifications enabled. SMTP {Host}:{Port} as {UserName}».",
    )
    add_heading(document, "13.2. SQL Server обязателен: без сервера хост не поднимается", 2)
    add_paragraph(
        document,
        "RequiredSqlConnection.EnsureExists проверяет SqlConnection:ConnectionString (бизнес-база) и "
        "ServiceBus:ConnectionString (транспорт NServiceBus). Нет строки подключения или в ней нет имени каталога — "
        "в лог Error «… is not configured» / «does not contain a database name», процесс не стартует. "
        "Сервер недоступен (нет сети, неверный логин, таймаут Open к master) — Error "
        "«Cannot connect to database {Database} ({Setting}). WebAgent will not start» с исключением, хост не поднимается. "
        "Необработанный сбой старта в Program.cs пишется как Fatal «WebAgent failed to start» и сбрасывается Log.CloseAndFlush, "
        "чтобы запись успела попасть в файл, даже если процесс сразу завершился.",
    )
    add_heading(document, "13.3. Нет каталога, но сервер жив: база создаётся, хост стартует", 2)
    add_paragraph(
        document,
        "Отсутствие самой базы — не ошибка. EnsureExists подключается к master и выполняет CREATE DATABASE, "
        "если DB_ID каталога пуст. Успешное создание пишется как Information: "
        "«Database {Database} did not exist and was created ({Setting}). WebAgent will start». "
        "Так создаются FieldEventManagementSystemDB и FieldEventManagementSystemTransportDB. "
        "Затем EnsureBusinessSchema вызывает Repository.EnsureDatabaseAsync: если таблиц ещё нет, они создаются. "
        "Очередь NServiceBus поднимает свои таблицы через EnableInstallers. "
        "Итог: чистая машина с живым SQL Server получает каталоги и схему, слушатель стартует. "
        "CREATE не удался (нет прав, диск заполнен) — это уже ошибка подключения, хост не поднимается, причина в логе.",
    )
    add_table(
        document,
        ["Зависимость", "Ситуация", "Поведение хоста", "Лог"],
        [
            [
                "Mail (SMTP Gmail)",
                "Нет Host / UserName / Password или неверный Port",
                "Стартует; уведомления выключены",
                "Warning: Mail notifications are disabled",
            ],
            [
                "Mail (SMTP Gmail)",
                "Секция задана полностью",
                "Стартует; письма включены",
                "Information: Mail notifications enabled",
            ],
            [
                "SQL Server",
                "Нет connection string или сервер недоступен",
                "Не поднимается",
                "Error: Cannot connect / is not configured; Fatal при падении процесса",
            ],
            [
                "Каталог БД",
                "Сервер жив, базы ещё нет",
                "CREATE DATABASE, затем старт",
                "Information: Database … was created",
            ],
            [
                "Схема бизнес-базы",
                "Каталог пустой",
                "EnsureDatabaseAsync создаёт таблицы, старт",
                "Error только если схема не создалась",
            ],
        ],
        col_widths=[3.4, 4.4, 4.4, 4.8],
    )
    add_caption(document, "Таблица 8. Политика старта WebAgent")

    add_heading(document, "14. Наблюдаемость и эксплуатация", 1)
    add_paragraph(
        document,
        "Фоновый слушатель бесполезен, если нельзя понять, жив ли он. Поэтому WebAgent публикует /health "
        "(self, database, disk, memory, network) и UI на /health-ui. Проверка database делает CanConnectAsync к FieldEventManagementSystemDB. "
        "Файловые логи Serilog с суточной ротацией (10 файлов) фиксируют режим запуска, отказ незарегистрированного источника, "
        "геокодирование, постановку писем («queueing mail to dispatcher», «Mail sent to {To}») и ответы Backend. "
        "Это часть сопровождения: инцидент расследуется по EventId без отладчика. "
        "Политика старта (почта выключается, SQL обязателен, каталог создаётся) описана в §13.",
    )
    add_paragraph(
        document,
        "Отладочный контур отделён от боевого. Swagger UI, генерация OpenAPI и AddEndpointsApiExplorer существуют только при Hosting:Mode = Test. "
        "В Production эти сервисы не регистрируются: запрос /swagger не обслуживается. "
        "Health checks остаются в обоих режимах, потому что это эксплуатация, а не документация API. "
        "Рисунок 3 — страница /health-ui/healthchecks работающего WebAgent: процесс (self), база FieldEventManagementSystemDB, "
        "диск, память и сеть — все Healthy.",
    )
    add_figure(
        document,
        "health-ui.png",
        "Рисунок 3. Health Checks UI: WebAgent, база, диск, память и сеть в состоянии Healthy",
    )

    add_heading(document, "15. Автоматизированные тесты (xUnit)", 1)
    add_paragraph(
        document,
        "Сопровождаемость открытой архитектуры подтверждается отдельным тестовым проектом FieldEventManagementSystem.WebAgent.Tests. "
        "Выбран xUnit как стандартный раннер для .NET 10: он входит в Visual Studio Test Explorer и запускается командой dotnet test. "
        "Тесты не поднимают SQL Server и не ходят в Gmail или Nominatim вживую: каталог и события живут в EF Core InMemory, "
        "HTTP-клиенты и IMessageSession подменяются NSubstitute, сага проверяется через NServiceBus.Testing.TestableSaga.",
    )
    add_paragraph(
        document,
        "Это сознательный выбор границ теста. Интеграционный прогон всего хоста с транспортной базой был бы ближе к end-to-end, "
        "но медленнее и хрупже на машине кандидата. Unit-контур закрывает решения задания: отказ незарегистрированного источника, "
        "очередь вместо синхронного Backend, параллельные ветки саги, идемпотентная запись, письма только активным диспетчерам, "
        "скрытие Swagger через Hosting:Mode.",
    )
    add_table(
        document,
        ["Область", "Что проверяется"],
        [
            ["Hosting.Create", "Режимы Test и Production, отказ при пустом или неизвестном Mode"],
            ["QueryService", "403-логика незарегистрированного SourceId, список EventSources, SendLocal StartNewEventCommand"],
            ["EventsController", "403 без источника, 400 без описания или без локации, 200 при валидном сигнале"],
            ["EventSourcesController", "GET возвращает Id, Name и SourceType из каталога"],
            ["NewEventSaga", "Геокодирование, если нет координат; иначе параллельно persist, submit, notify; завершение по NewEventSubmitted"],
            ["PersistNewEventHandler", "Одна вставка EventMessages, повтор той же команды не создаёт дубль"],
            ["NotifyDispatchersHandler", "Письмо только активному менеджеру с Email, содержащим «@»; при отключённой почте команды не ставятся"],
            ["AddMailNotification / Mail", "Без SMTP хост стартует, уведомления выключены; при полной секции Mail — MailSender"],
            ["RequiredSqlConnection", "Нет сервера SQL — хост не стартует; нет каталога — база создаётся, хост стартует"],
            ["SubmitNewEventHandler", "POST api/EventsReader/NewEvent; при 500 — исключение и нет завершения саги"],
            ["AddressGeocoder / GeocodeAddressHandler", "Nominatim lat/lon → X/Y; пустой адрес отвергается"],
            ["Repository", "Обрезка Title и Address по ограничениям таблицы, отказ при неизвестном источнике"],
        ],
        col_widths=[5.5, 11.5],
    )
    add_caption(document, "Таблица 9. Покрытие FieldEventManagementSystem.WebAgent.Tests")
    add_paragraph(
        document,
        "Проект подключён к solution в папке WebAgent. На момент описания набор содержит 42 зелёных теста. "
        "Запуск: dotnet test FieldEventManagementSystem.WebAgent.Tests. "
        "Так кандидат показывает не только выбранную архитектуру, но и то, что её инварианты можно проверять автоматически после каждой правки.",
    )

    add_heading(document, "16. Сводка соответствия заданию", 1)
    add_table(
        document,
        ["Требование задания", "Как закрыто в WebAgent"],
        [
            [
                "Самостоятельный фоновый слушатель",
                "Отдельный процесс ASP.NET Core + endpoint NServiceBus, работает непрерывно",
            ],
            [
                "Сбор событий из множества источников",
                "Единый HTTP-фасад и каталог EventSources; тип канала не зашит в код приёма",
            ],
            [
                "Передача на центральный сервер",
                "HTTPS POST /api/EventsReader/NewEvent после обогащения",
            ],
            [
                "Открытая архитектура, обоснование",
                "Порты вход/шина/выход; слои проектов; сага как ядро, адаптеры по краям",
            ],
            [
                "Не менее двух альтернатив Agent",
                "Синхронный HTTP; Worker+брокер; выбран HTTP + NServiceBus/SQL",
            ],
            [
                "Как Agent доступен внешнему миру",
                "POST /api/Events/NewEvent (описание и локация обязательны: иначе 400 и лог), GET /api/EventSources; Swagger только в Test",
            ],
            [
                "Механизм связи с сервером",
                "REST+API key; отвергнуты общая шина NSB и gRPC; границы описаны в §7",
            ],
            [
                "Аутентификация источника",
                "Выданный SourceId, проверка по EventSources, 403 и лог при отказе",
            ],
            [
                "Сервер недоступен — событие не теряется",
                "SendLocal, SQL-очередь, persist в БД, повторы Submit, письмо диспетчеру независимо от Backend, error queue",
            ],
            [
                "Уведомление диспетчера почтой",
                "NotifyDispatchers → SendMailCommand; MailKit Gmail; 10 повторов; без SMTP хост стартует, письма выключены (§8, §13)",
            ],
            [
                "Старт без SQL / без каталога",
                "Нет сервера — хост не поднимается, ошибка в лог; нет базы — CREATE DATABASE и старт (§13)",
            ],
            [
                "Легко подключить новый источник",
                "Строка в EventSources; GET /api/EventSources сразу отдаёт новый Id; код Agent не меняется",
            ],
        ],
        col_widths=[6.5, 10.5],
    )
    add_caption(document, "Таблица 10. Трассировка требований задания")

    add_heading(document, "17. Заключение", 1)
    add_paragraph(
        document,
        "WebAgent спроектирован как настоящий слушатель, а не как прокси до Backend. "
        "Открытость архитектуры выражена не лозунгом, а конкретным разделением: универсальный HTTP-вход для источников, "
        "локальная надёжная шина для обработки, узкий аутентифицированный HTTP-выход на центральный сервер. "
        "Выбор ASP.NET Core вместе с NServiceBus на SQL Server — компромисс между доступностью для разнородных источников "
        "и гарантией, что принятое событие переживёт и перезапуск Agent, и простой Backend. "
        "Источник аутентифицируется выданным SourceId, сервер — отдельным API-ключом. "
        "Каталог источников отдаётся GET /api/EventSources, новый канал подключается записью в таблице, без изменения ядра. "
        "Режим Test или Production задаётся в appsettings.json; Swagger существует только в тестовом режиме. "
        "Диспетчер узнаёт о событии письмом: сага не вызывает SMTP сама — NotifyDispatchersHandler ставит SendMailCommand, "
        "MailKit отправляет текст через Gmail, отказ почты повторяется десять раз и не откатывает запись в базу. "
        "Почта при старте необязательна: нет SMTP — предупреждение в лог и отключение уведомлений, слушатель поднимается. "
        "SQL Server обязателен: нет подключения — хост не поднимается, причина в логе; нет каталога, но сервер жив — база создаётся, хост стартует. "
        "Инварианты закреплены проектом xUnit, поэтому изменение саги или входного контракта сразу видно в тестах. "
        "Это ровно та граница ответственности, которую задание требует обосновать и показать.",
    )

    document.save(OUTPUT)
    print(OUTPUT)


if __name__ == "__main__":
    build()
