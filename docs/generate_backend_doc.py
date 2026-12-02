# -*- coding: utf-8 -*-
import os

from docx import Document
from docx.enum.table import WD_TABLE_ALIGNMENT
from docx.enum.text import WD_ALIGN_PARAGRAPH, WD_LINE_SPACING
from docx.oxml import OxmlElement
from docx.oxml.ns import qn
from docx.shared import Cm, Pt, RGBColor

DOCS_DIR = r"C:\Projects\FieldEventManagementSystem\docs"
SCREENSHOTS = os.path.join(DOCS_DIR, "screenshots")
OUTPUT = os.path.join(DOCS_DIR, "Описание_BackendApplication.docx")
OUTPUT_FALLBACK = os.path.join(DOCS_DIR, "Описание_BackendApplication_full.docx")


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
    run = paragraph.add_run("Field Event Management System  ·  BackendApplication  ·  ")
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
    if not os.path.isfile(path):
        return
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
    run = subtitle.add_run("Центральный сервер — BackendApplication")
    set_run_font(run, size=20, bold=True, color=RGBColor(0x1F, 0x3A, 0x5F))

    cap = document.add_paragraph()
    cap.alignment = WD_ALIGN_PARAGRAPH.CENTER
    cap.paragraph_format.first_line_indent = Cm(0)
    cap.paragraph_format.space_after = Pt(18)
    run = cap.add_run(
        "Полное описание компонента BackendApplication:\n"
        "способы авторизации, связь с Angular (HTTP и SignalR),\n"
        "связь с WebAgent, распределённые транзакции NServiceBus,\n"
        "функции и алгоритмы работы"
    )
    set_run_font(run, size=13, italic=True)

    add_heading(document, "1. Назначение компонента", 1)
    add_paragraph(
        document,
        "BackendApplication — центральный сервер системы Field Event Management System. "
        "Это отдельный процесс ASP.NET Core (.NET 10), который обслуживает людей (диспетчера и полевого оператора) "
        "и принимает уже нормализованные события от самостоятельного слушателя WebAgent. "
        "Сервер не слушает улицу, не геокодирует адреса и не ведёт сагу нового события: эти обязанности закрыты в WebAgent. "
        "Зона Backend начинается в момент, когда событие уже имеет EventId, координаты и зарегистрированный источник, "
        "и заканчивается там, где живут панели, назначение исполнителя, статусы, заявки, присутствие в сети и учёт сотрудников.",
    )
    add_paragraph(
        document,
        "На практике Backend выполняет четыре связанные функции. Первая — шлюз Angular: чтение согласованного снимка панели "
        "и команды диспетчера и оператора. Вторая — живой канал SignalR: онлайн/офлайн сотрудников и уведомление о том, "
        "что стол событий изменился. Третья — служебный вход WebAgent: идемпотентная запись события в общую бизнес-базу. "
        "Четвёртая — локальная шина NServiceBus только для почты: надёжная отправка письма оператору после назначения. "
        "Эти контуры разделяют аутентификацию, транспорт и ответственность, чтобы сбой одного клиента не останавливал остальные.",
    )

    add_heading(document, "2. Место Backend в системе", 1)
    add_paragraph(
        document,
        "Система разделена на три контура, которые развиваются независимо, но сходятся на общей модели события:",
    )
    add_bullet(document, "Источники (веб-форма и внешние системы) вызывают WebAgent, а не Backend.")
    add_bullet(document, "WebAgent — слушатель: проверка источника, геокодирование, persist, письмо диспетчерам, HTTPS-сдача события на сервер.")
    add_bullet(document, "BackendApplication — сервер людей и панелей: JWT, SignalR, команды стола, приём события от Agent, письмо оператору.")
    add_bullet(document, "Angular Front — отдельный origin (localhost:4200 / 4201): панели диспетчера и оператора, админка сотрудников.")
    add_paragraph(
        document,
        "Общая бизнес-база (каталог FieldEventManagementSystemDB, таблицы Employees, EventSources, EventMessages, "
        "EventHistories, EventClaimRequests) — единственное место, где событие существует как факт для панелей. "
        "Очереди NServiceBus у Agent и у Backend — разные базы и разные endpoint. "
        "Событие не «переезжает» по шине из Agent в Backend: оно сдаётся HTTP POST. "
        "Шина на стороне сервера обслуживает только SendMailCommand. "
        "Так исключается скрытая распределённая транзакция между процессами слушателя и панелей.",
    )
    add_table(
        document,
        ["Контур", "Процесс", "Как входит в Backend", "Аутентификация"],
        [
            ["Люди / UI", "Angular Front", "REST /api/* и WebSocket /hubs/presence", "JWT Bearer, роль Manager или FieldOperator"],
            ["Слушатель", "WebAgent", "HTTPS POST /api/EventsReader/NewEvent", "заголовок X-Api-Key, схема ApiKey"],
            ["Почта сервера", "endpoint BackendApplication", "NServiceBus SendLocal SendMailCommand", "внутренняя очередь, не HTTP"],
            ["Наблюдаемость", "тот же хост", "GET /health, /health-ui", "без JWT"],
        ],
        col_widths=[3.4, 3.8, 5.6, 4.2],
    )
    add_caption(document, "Таблица 1. Внешние контуры BackendApplication")

    add_heading(document, "3. Состав проектов и запуск", 1)
    add_paragraph(
        document,
        "Хост — FieldEventManagementSystem.BackendApplication (Program.cs). "
        "Прикладной слой — BackendApplication.ApplicationModel: контроллеры, JWT и ApiKey, SignalR, панели, стол, сотрудники, health, DI. "
        "Контракты HTTP и DTO — BackendApplication.ServiceModel. "
        "Домен и EF — DomainModel и DataManagement.EntityModel. "
        "Почта — общая библиотека Notification.Mail. "
        "Конфигурация — Options (Authentication, WebAgent, Cors, Frontend, Hosting, SqlConnection, ServiceBus, Mail).",
    )
    add_paragraph(
        document,
        "Старт хоста жёстко упорядочен. Program оборачивает сборку в try / catch / finally: при падении — Serilog Fatal "
        "«BackendApplication failed to start», в любом случае CloseAndFlush. "
        "Последовательность: AddSerilog → AddNServiceBus (создание транспортной БД при отсутствии, EnableInstallers) → "
        "AddApplicationModel (проверка SqlConnection, Authentication, WebAgent:ApiKey, Cors:Origins, Hosting:Mode) → "
        "Build → AddUsings (pipeline, MapControllers, MapHub, health) → InitializeDatabaseAsync (таблицы, seed, все Offline) → Run. "
        "Пустые или неверные обязательные настройки — InvalidOperationException, процесс не поднимает полуготовый API.",
    )
    add_heading(document, "3.1. Режимы Test и Production", 2)
    add_paragraph(
        document,
        "Режим задаётся секцией Hosting:Mode в appsettings.json — так же, как у WebAgent. "
        "Допустимы только Test и Production. ASPNETCORE_ENVIRONMENT не подменяет Mode: Development может идти с Production. "
        "В Test включаются OpenAPI, Swagger UI и MapOpenApi. В Production документация контракта выключена полностью. "
        "Прикладной API, SignalR, EventsReader, почта и health checks в обоих режимах одинаковы. "
        "Выбранный режим пишется в лог: «Backend hosting mode: {Mode}».",
    )
    add_table(
        document,
        ["Режим", "Swagger / OpenAPI", "Прикладной контур"],
        [
            ["Test", "Включены (/swagger, Swagger UI)", "Login, панели, команды, Employees, EventsReader, SignalR, health"],
            ["Production", "Выключены", "Тот же прикладной контур без документации API"],
        ],
        col_widths=[3.5, 5.5, 8.0],
    )
    add_caption(document, "Таблица 2. Hosting:Mode")
    add_paragraph(
        document,
        "Порты development: IIS Express sslPort 44387 (этот адрес прописан в Angular environment.apiUrl), "
        "профили Kestrel http://localhost:5131 и https://localhost:7285. "
        "Политика CORS: Origins из appsettings (http://localhost:4200, :4201 и 127.0.0.1). "
        "AllowAnyHeader / AllowAnyMethod, без cookie-credentials — Angular ходит с Authorization: Bearer и withCredentials: false. "
        "UseHttpsRedirection включён. UseAuthentication стоит перед UseAuthorization и MapHub.",
    )

    add_heading(document, "4. Способы авторизации", 1)
    add_paragraph(
        document,
        "На одном хосте сосуществуют две схемы ASP.NET Core Authentication, которые никогда не подменяют друг друга. "
        "Схема по умолчанию — JwtBearer: ею защищены панели, команды стола, сотрудники и хаб присутствия. "
        "Вторая схема — ApiKey (класс ApiKeyAuthenticationHandler): ею защищён только EventsReader. "
        "Angular не знает ключа Agent, Agent не умеет логиниться как сотрудник. "
        "Это сознательное разделение субъектов: человек с ролью и служебный процесс слушателя.",
    )

    add_heading(document, "4.1. JWT сотрудников (Angular)", 2)
    add_paragraph(
        document,
        "Вход — анонимный POST /api/Authentication/Login с телом { email, password }. "
        "AuthenticationService ищет сотрудника по точному email, проверяет IsActive и PasswordHasher<Employee> "
        "(ASP.NET Identity, алгоритм Identity V3). "
        "Неверный пароль, неактивный или отсутствующий сотрудник дают одинаковый 401 «Invalid email or password» — "
        "чтобы не раскрывать, существует ли учётная запись. Пустые поля — 400.",
    )
    add_paragraph(
        document,
        "Успех выпускает JWT HMAC-SHA256 (SigningCredentials, SymmetricSecurityKey из Authentication:SigningKey, длина ключа не меньше 32). "
        "Issuer и Audience берутся из конфигурации и проверяются при каждом запросе (ValidateIssuer, ValidateAudience, "
        "ValidateLifetime, ValidateIssuerSigningKey, ClockSkew = 1 минута). "
        "Срок жизни — Authentication:TokenLifetimeMinutes (по умолчанию 480, восемь часов). "
        "В токене четыре утверждения: sub = идентификатор сотрудника, email, ClaimTypes.Name = отображаемое имя, "
        "ClaimTypes.Role = имя перечисления EmployeeType («Manager» или «FieldOperator»). "
        "Подпись и срок сами по себе не отзывают деактивированного или пониженного в правах сотрудника, "
        "поэтому JwtBearerEvents.OnTokenValidated вызывает EmployeeTokenGuard: по sub загружается строка Employees, "
        "запрос отклоняется (context.Fail), если сотрудник неактивен или роль в БД не совпадает с ClaimTypes.Role. "
        "Это один запрос к БД на каждый JWT-вызов, включая хаб. "
        "Ответ LoginResponse отдаёт accessToken, expiresAt, employeeId, name, email, employeeType. "
        "Angular кладёт сессию в sessionStorage и с этого момента шлёт заголовок Authorization: Bearer через interceptor. "
        "Запрос на Login interceptor не подписывает.",
    )
    add_paragraph(
        document,
        "Авторизация по роли выполняется атрибутами контроллеров. "
        "[Authorize] без роли требует любой валидный JWT. "
        "[Authorize(Roles = nameof(EmployeeType.Manager))] открывает снимок диспетчера, Operators, Employees, "
        "назначение, передачу, приоритет, закрытие, отмену, разбор заявок. "
        "[Authorize(Roles = nameof(EmployeeType.FieldOperator))] открывает снимок оператора, смену своего статуса, "
        "комментарий и заявку на свободное событие. "
        "Идентификатор действующего лица команды берётся из токена (UserExtensions.EmployeeId: NameIdentifier или JWT sub), "
        "а не из тела запроса — оператор не может подписать чужой employeeId.",
    )
    add_table(
        document,
        ["Элемент JWT", "Откуда", "Зачем"],
        [
            ["alg HS256, симметричный ключ", "Authentication:SigningKey", "Один секрет у издателя и проверяющего; отдельный IdP не нужен"],
            ["iss / aud", "Authentication:Issuer / Audience", "Токен чужого сервиса не принимается"],
            ["exp + ClockSkew 1 мин", "TokenLifetimeMinutes", "Сессия конечна, часы клиентов могут расходиться"],
            ["sub", "Employee.Id", "Кто действует в командах стола и на хабе"],
            ["role", "EmployeeType.ToString()", "Разделение диспетчера и полевого оператора"],
            ["email, name", "Employee", "Панель показывает человека без повторного запроса профиля"],
        ],
        col_widths=[4.2, 5.0, 7.8],
    )
    add_caption(document, "Таблица 3. Устройство JWT")
    add_paragraph(
        document,
        "Почему JWT, а не cookie-сессия. Клиент — отдельный Angular-origin. Bearer проще для CORS и для WebSocket: "
        "браузер не умеет поставить Authorization на handshake SignalR, поэтому тот же токен передаётся query-параметром "
        "access_token, и только если путь начинается с /hubs/presence (JwtBearerEvents.OnMessageReceived). "
        "Токен в query не принимается для обычных REST-ресурсов. "
        "withCredentials на хабе выключен: cookie-аутентификация не используется.",
    )

    add_heading(document, "4.2. API-ключ WebAgent", 2)
    add_paragraph(
        document,
        "EventsReaderController помечен [Authorize(AuthenticationSchemes = WebAgent.AuthenticationScheme)], "
        "где AuthenticationScheme = «ApiKey». "
        "JwtBearer этот ресурс не открывает: даже валидный токен диспетчера даёт 401, если нет заголовка X-Api-Key. "
        "Обработчик ApiKeyAuthenticationHandler читает заголовок Backend.ApiKeyHeaderName («X-Api-Key»). "
        "Пустой заголовок — AuthenticateResult.NoResult (схема не сработала). "
        "Несовпадение с WebAgent:ApiKey — Fail «Invalid API key». "
        "Сравнение идёт в постоянном времени (CryptographicOperations.FixedTimeEquals по UTF-8 байтам одинаковой длины), "
        "чтобы не давать оракул по времени ответа. "
        "При успехе выдаётся ticket с именем «WebAgent» и ролью «WebAgent» — этого достаточно, чтобы пройти Authorize, "
        "но таких claims нет у сотрудников, и наоборот.",
    )
    add_paragraph(
        document,
        "На стороне слушателя ключ не вводится вручную. "
        "WebAgent при старте регистрирует именованный HttpClient «Backend»: BaseAddress из Backend:BaseAddress, "
        "заголовок X-Api-Key из Backend:ApiKey. "
        "SubmitNewEventHandler каждый раз берёт этот клиент и вызывает POST api/EventsReader/NewEvent. "
        "Ключи в appsettings Agent и сервера должны совпадать. "
        "Смена ключа — операция конфигурации обоих процессов, не операция Login.",
    )

    add_heading(document, "4.3. Сосуществование схем и Swagger", 2)
    add_paragraph(
        document,
        "AddAuthentication ставит JwtBearer схемой по умолчанию и дополнительно регистрирует AddScheme<…, ApiKeyAuthenticationHandler>. "
        "Контроллер, который не указывает AuthenticationSchemes, проверяется только JWT. "
        "Контроллер EventsReader указывает схему явно — JWT даже не пробуется как достаточное доказательство. "
        "Health checks публикуются AllowAnonymous: это служебный контур наблюдаемости.",
    )
    add_paragraph(
        document,
        "В режиме Test Swagger объявляет две security definition: ApiKey (header X-Api-Key) и Bearer (HTTP bearer JWT). "
        "SwaggerAuthorizationFilter смотрит атрибуты действия и контроллера: "
        "если схема WebAgent — в операции остаётся только ApiKey; иначе при наличии Authorize — только Bearer. "
        "Так «Try it out» не предлагает диспетчерский JWT для входа Agent и не предлагает ключ для панелей.",
    )
    add_table(
        document,
        ["Клиент", "Как доказывает право", "Что получает при отказе"],
        [
            ["Angular, нет токена / просрочен", "нет Authorization", "401 на панелях, командах, хабе"],
            ["Angular, роль FieldOperator", "JWT role=FieldOperator", "403 на /api/Panels/Manager, Employees, assign"],
            ["Angular, роль Manager", "JWT role=Manager", "403 на смену статуса чужого события (это уже правило стола)"],
            ["WebAgent, нет X-Api-Key", "—", "401 на EventsReader"],
            ["WebAgent, неверный ключ", "X-Api-Key", "401 Invalid API key"],
            ["Диспетчер с JWT на EventsReader", "Bearer без ApiKey-схемы", "401: ресурс требует схему ApiKey"],
        ],
        col_widths=[4.6, 4.8, 7.6],
    )
    add_caption(document, "Таблица 4. Отказы авторизации")

    add_heading(document, "5. Связь с Angular", 1)
    add_paragraph(
        document,
        "Angular — единственный человеческий клиент Backend. "
        "Связь двусторонняя по характеру данных, но по транспорту это два канала: "
        "HTTPS JSON для чтения снимка и команд, WebSocket (SignalR) для push. "
        "Снимок панели не стримится целиком: клиент держит локальное состояние и перечитывает GET после своего действия "
        "или после события DeskChanged. Присутствие операторов обновляется сразу из PresenceChanged, без повторного GET.",
    )

    add_heading(document, "5.1. Канал HTTP: контроллеры шлюза", 2)
    add_paragraph(
        document,
        "Все прикладные контроллеры живут в ApplicationModel, маршрут api/[controller]. "
        "Тела запросов и ответов — ServiceModel, JSON camelCase. "
        "Ошибки команд стола — DeskException с HTTP-кодом (400, 403, 404, 409), контроллер возвращает StatusCode и текст. "
        "Успех мутации — 200 без тела; клиент сам вызывает GET панели.",
    )
    add_table(
        document,
        ["Контроллер", "Метод", "Кто", "Назначение"],
        [
            ["Authentication", "POST /Login", "аноним", "Выпуск JWT"],
            ["Panels", "GET /Manager", "Manager", "Снимок стола: операторы, события, история, notices, заявки"],
            ["Panels", "GET /FieldOperator", "FieldOperator", "Свои события, FreeEvents, история, notices"],
            ["Operators", "GET /", "Manager", "Операторы с email, presence и списком порученных событий"],
            ["Employees", "GET /", "Manager", "Все сотрудники, включая неактивных"],
            ["Employees", "POST /", "Manager", "Создать сотрудника (имя, email, телефон, тип, пароль)"],
            ["Employees", "PUT /{id}", "Manager", "Изменить карточку и IsActive"],
            ["Employees", "PUT /{id}/password", "Manager", "Сменить пароль (PasswordHasher)"],
            ["Events", "POST /{id}/assign", "Manager", "Назначить свободное Received"],
            ["Events", "POST /{id}/transfer", "Manager", "Передать уже назначенное другому оператору"],
            ["Events", "PUT /{id}/priority", "Manager", "Low / Normal / High"],
            ["Events", "POST /{id}/close|cancel", "Manager", "Терминальный статус"],
            ["Events", "PUT /{id}/status", "FieldOperator", "Assigned→InProgress→AwaitingInfo↔InProgress"],
            ["Events", "POST /{id}/comments", "FieldOperator", "Комментарий в историю"],
            ["Events", "POST /{id}/claims", "FieldOperator", "Заявка на свободное Received"],
            ["Claims", "POST /{id}/accept|reject", "Manager", "Принять (это assign) или отклонить заявку"],
        ],
        col_widths=[3.2, 4.4, 3.0, 6.4],
    )
    add_caption(document, "Таблица 5. HTTP-шлюз Angular")
    add_paragraph(
        document,
        "На клиенте сервис Panels повторяет эти пути один в один. "
        "Interceptor добавляет Bearer ко всем запросам, кроме Login. "
        "После успеха assign / transfer / status / claim диспетчер и оператор вызывают reload снимка. "
        "Дополнительно reload срабатывает по DeskChanged (debounce 250 мс), чтобы чужое действие "
        "(новое событие от Agent, назначение коллеги) появилось без F5.",
    )

    add_heading(document, "5.2. Снимок панели", 2)
    add_paragraph(
        document,
        "PanelService один раз читает активных сотрудников, все EventMessages, истории и заявки, затем режет картину по роли. "
        "Терминальные Closed и Cancelled в текущий снимок не входят. "
        "Каждое событие несёт Title, Description, Address, Priority, Status, AssignedEmployeeId/Name, Latitude, Longitude. "
        "Координаты берутся из owned-типа EventMessages (колонки Latitude/Longitude) — карта в UI больше не требует отдельного запроса.",
    )
    add_paragraph(
        document,
        "Панель менеджера: полевые операторы с EmployeeStatus, все незакрытые события, история по ним, "
        "notices «אירוע חדש» для каждого Received и тексты заявок, отдельный список pending-заявок. "
        "Панель оператора: только события, где AssignedEmployeeId равен sub токена; "
        "FreeEvents — Received без исполнителя; notices «שויך אליך אירוע» и свои pending-заявки. "
        "Исполнитель, если колонка AssignedEmployeeId пуста, восстанавливается из принятой заявки или из последней записи истории "
        "оператора для статусов Assigned / InProgress / AwaitingInfo — запасной путь для строк, созданных до появления колонки.",
    )
    add_paragraph(
        document,
        "Почему GET-снимок, а не четыре мелких ресурса. Панель должна показать согласованную картину "
        "(событие + исполнитель + история + заявка) на один момент. "
        "Расщепление чтения увеличило бы гонки между запросами. Запись намеренно вынесена в команды: "
        "после 200 клиент заново читает снимок или получает DeskChanged.",
    )

    add_heading(document, "5.3. Канал WebSocket: SignalR", 2)
    add_paragraph(
        document,
        "Хаб PresenceHub сидит на /hubs/presence и требует JWT ([Authorize] без указания ApiKey). "
        "MapHub выполняется после UseAuthentication. "
        "Angular PresenceConnection строит HubConnectionBuilder.withUrl(apiUrl + '/hubs/presence', { accessTokenFactory, withCredentials: false }) "
        "и включает withAutomaticReconnect. "
        "Старт хаба привязан к сессии: effect в корневом компоненте вызывает presence.start(accessToken) после login "
        "и presence.stop() (invoke Leave, затем stop) после logout. "
        "На соединении подписаны два серверных метода: PresenceChanged и DeskChanged.",
    )
    add_heading(document, "5.3.1. Алгоритм присутствия", 3)
    add_paragraph(
        document,
        "PresenceTracker хранит в памяти набор ConnectionId на каждого сотрудника. "
        "OnConnectedAsync разбирает sub/NameIdentifier и зовёт PresenceService.ConnectedAsync: "
        "неактивный или неизвестный сотрудник — Context.Abort. "
        "Группы берутся из текущей роли в БД, не из JWT: employee:{id} и role:Manager / role:FieldOperator. "
        "Если это первое соединение сотрудника, пишется Employees.EmployeeStatus = Online "
        "и PresenceChanged { employeeId, presence } уходит только в группу менеджеров. "
        "Вторая вкладка того же человека набор только пополняет, повторного Online нет. "
        "Смена роли или деактивация в админке вызывает IDeskMembership.SyncAsync: открытые соединения "
        "перекладываются в новую role-группу или снимаются с групп сразу, без ожидания reconnect. "
        "Повторная активация снова добавляет соединение и в role:*, и в employee:{id}.",
    )
    add_paragraph(
        document,
        "Обычный обрыв сокета (refresh, кратковременный разрыв сети) не ставит Offline сразу: "
        "ждётся 5 секунд. Если за это время сотрудник снова подключился, таймер отменяется. "
        "Logout вызывает хаб-метод Leave() — Offline немедленно. "
        "При старте процесса InitializeDatabaseAsync вызывает SetAllEmployeesOfflineAsync: после перезапуска сервера "
        "никто не остаётся «онлайн» призраком. "
        "Клиент диспетчера применяет PresenceChanged локально к списку операторов, не перечитывая всю панель.",
    )
    add_heading(document, "5.3.2. Алгоритм живого стола", 3)
    add_paragraph(
        document,
        "IDeskPublisher (реализация DeskPublisher) шлёт DeskChanged { kind, eventId } не в Clients.All, а в SignalR-группы. "
        "При подключении соединение попадает в role:Manager или role:FieldOperator (роль из БД) и в employee:{id}. "
        "Диспетчеры всегда в группе менеджеров. Свободное событие (новое Received, assign/accept, close без исполнителя) "
        "идёт ещё в группу операторов — им нужен список свободных. Назначенное событие, заявка, комментарий и смена статуса "
        "идут менеджерам и конкретному технику (employee:{id}); при transfer — ещё предыдущему исполнителю. "
        "staff — только менеджерам. Идентификаторы чужих назначенных событий операторам больше не рассылаются. "
        "kind = «event» — новое Received от Agent или изменение события на столе; "
        "«claim» — заявка создана или отклонена; «staff» — изменился справочник сотрудников. "
        "Публикация стоит после успешного SaveChanges: клиент, получив push, делает GET и видит уже записанное состояние. "
        "DeskChanged уходит и когда Backend сам вставил строку, и когда Agent уже записал её первым: "
        "PersistNewEventCommand и SubmitNewEventCommand идут параллельно в одну FieldEventManagementSystemDB, "
        "и skip insert сам по себе не значит, что диспетчер уже видел событие. "
        "Повторный reload идемпотентен. "
        "Так закрыт разрыв «presence живое, список событий — только после F5».",
    )
    add_table(
        document,
        ["Событие хаба", "Кто шлёт", "Когда", "Что делает Angular"],
        [
            ["PresenceChanged", "PresenceService", "Группа Manager: Online/Offline", "Обновляет presence оператора на месте"],
            ["DeskChanged event", "EventsReader, EventDeskService", "Группы Manager / Operators или employee:{id}", "reload снимка панели"],
            ["DeskChanged claim", "EventDeskService", "Manager + employee заявителя", "reload (заявки в notices менеджера)"],
            ["DeskChanged staff", "EmployeesService", "Только группа Manager", "reload панели и списка Employees"],
        ],
        col_widths=[3.6, 3.6, 5.2, 4.6],
    )
    add_caption(document, "Таблица 6. Контракт SignalR /hubs/presence")
    add_paragraph(
        document,
        "Альтернатива — polling GET каждые N секунд — отвергнута: лишняя нагрузка и запаздывание. "
        "SignalR даёт push на тот же CORS-origin. "
        "Токен в query только для handshake WebSocket — вынужденное ограничение браузера, закрытое проверкой пути. "
        "Потерянные во время обрыва DeskChanged клиент не догоняет реплеем: после reconnect достаточно F5 или следующего push; "
        "presence при этом восстанавливается самим фактом OnConnectedAsync.",
    )

    add_heading(document, "6. Связь с WebAgent", 1)
    add_paragraph(
        document,
        "Слушатель и сервер связаны намеренно узко: один HTTPS-метод, один заголовок, одна идемпотентная запись. "
        "Они не разделяют endpoint NServiceBus и не подписываются на команды друг друга. "
        "Сага NewEventSaga, геокодирование и письмо диспетчерам живут только в процессе WebAgent. "
        "Backend не вызывает Agent и не знает о Nominatim.",
    )

    add_heading(document, "6.1. Почему REST, а не общая шина", 2)
    add_paragraph(
        document,
        "Общая очередь команд саги между Agent и Backend связала бы время жизни слушателя со временем жизни панелей: "
        "недоступный сервер держал бы сагу, а тяжёлый SignalR делил бы поток с обработкой уличных событий. "
        "Задание требует самостоятельного Agent: событие должно сохраниться у слушателя, даже если Backend лежит. "
        "HTTPS POST с ключом даёт явную границу, понятный 401/403/400, повтор после подъёма сервера "
        "и возможность заменить UI или Agent, не меняя чужой транспорт. "
        "Идемпотентность по EventId снимает вопрос «кто хозяин строки»: первый успешный insert побеждает, второй вызов — 200 skip.",
    )

    add_heading(document, "6.2. Контракт POST /api/EventsReader/NewEvent", 2)
    add_paragraph(
        document,
        "Тело богаче уличного сигнала источника: EventId, Title, Description, Address, Coordinates { X, Y }, "
        "EventSource.Id, CreatedAt. "
        "X и Y — долгота и широта уже после геокодирования Agent. "
        "Backend пишет их в GeographicCoordinates.Longitude / Latitude. "
        "Проверки до базы: пустой EventId, пустой SourceId, отсутствие Coordinates — 400. "
        "Незарегистрированный EventSourceId — InvalidOperationException, ответ 403 (каталог источников должен совпадать). "
        "AddEventMessageIfMissingAsync: если EventId уже есть — false, лог «already exists», 200. "
        "Если строки нет — insert со статусом Received, приоритетом Normal, обрезкой полей (title 200, description 4000, address 500), "
        "лог «was missing», 200. "
        "DeskChanged(kind=event) публикуется в обоих случаях: иначе при выигрыше persist Agent диспетчер не получит live-обновление. "
        "Гонка двух insert ловится DbUpdateException: повторная проверка Any(EventId) превращает её в skip.",
    )
    add_table(
        document,
        ["Ответ", "Смысл"],
        [
            ["200, inserted", "Строки не было. Событие в EventMessages, панели получат DeskChanged"],
            ["200, skipped", "Строка уже есть (persist Agent или повтор саги). DeskChanged всё равно уходит"],
            ["400", "Нет EventId, SourceId или координат"],
            ["401", "Нет или неверен X-Api-Key"],
            ["403", "Источник не из каталога EventSources"],
        ],
        col_widths=[4.5, 12.5],
    )
    add_caption(document, "Таблица 7. Ответы EventsReader")
    add_paragraph(
        document,
        "На стороне Agent этот вызов делает SubmitNewEventHandler после (или параллельно с) persist. "
        "Неуспех HTTP бросает исключение, NServiceBus повторяет команду по политике слушателя, сага не завершается, "
        "пока не уйдёт NewEventSubmittedCommand. "
        "Когда Backend наконец отвечает 200 skip, сага всё равно завершается: событие уже в общей базе. "
        "Панель начинает показывать событие, как только сотрудник получит DeskChanged или сам обновит снимок.",
    )

    add_heading(document, "6.3. Общие данные и раздельные очереди", 2)
    add_paragraph(
        document,
        "Каталог источников на Backend поднимается seed при старте: те же GUID, что принимает WebAgent "
        "(DCBE6324-… WebMessage «אינטרנט», 2C7FBDE9-… Other «אחר»). "
        "Лишние строки EventSources удаляются, связанные события переносятся на fallback Other. "
        "Так POST Agent не получает 403 после чистой установки. "
        "Транспортная база NServiceBus у каждого процесса своя (ServiceBus:ConnectionString). "
        "Путать её с SqlConnection бизнес-данных нельзя: очереди не являются источником правды для панелей.",
    )

    add_heading(document, "7. Распределённые транзакции и NServiceBus", 1)
    add_paragraph(
        document,
        "Слово «распределённые» здесь относится не к двухфазному коммиту между Agent и Backend, "
        "а к надёжной доставке побочного эффекта (письма), которая не должна входить в ту же ACID-транзакцию, "
        "что и запись EventMessages. "
        "NServiceBus на Backend — локальный endpoint с SQL-транспортом: команда переживает рестарт процесса и сбой SMTP, "
        "пока recoverability не исчерпает повторы.",
    )

    add_heading(document, "7.1. Что шина на Backend делает и чего не делает", 2)
    add_paragraph(
        document,
        "EndpointName = BackendApplication. Транспорт — SqlServerTransport, TransportTransactionMode.ReceiveOnly: "
        "получение сообщения из очереди и прикладная работа обработчика не склеены в одну DTC-транзакцию с бизнес-БД. "
        "Персистентность — SqlPersistence, диалект MsSqlServer, те же строки подключения, что транспорт. "
        "Сериализация — SystemJsonSerializer. EnableInstallers создаёт таблицы очереди при старте. "
        "Если каталога транспортной БД нет, AddNServiceBus подключается к master и выполняет CREATE DATABASE. "
        "Лицензия NServiceBus — License.xml рядом с хостом.",
    )
    add_paragraph(
        document,
        "Конвенция команд узкая: DefiningCommandsAs только для типов IMailCommand. "
        "Единственная команда — SendMailCommand (To, Cc, Subject, Body, IsHtml). "
        "Обработчик SendMailHandler живёт в процессе BackendApplication и вызывает IMailSender (MailKit SMTP). "
        "Команды саги WebAgent (StartNewEventCommand, PersistNewEventCommand, SubmitNewEventCommand) этот endpoint не принимает. "
        "EventsReader не пользуется IMessageSession: запись события — обычный EF SaveChanges. "
        "Так исключается распределённая транзакция «insert в EventMessages + HTTP к самому себе + SMTP» на пути приёма события.",
    )

    add_heading(document, "7.2. Алгоритм SendLocal для письма", 2)
    add_paragraph(
        document,
        "IMailNotificationService.SendAsync собирает SendMailCommand и, если Mail.IsEnabled, вызывает IMessageSession.SendLocal. "
        "SendLocal кладёт сообщение в очередь того же endpoint: обработает его этот же процесс, но уже вне HTTP-запроса. "
        "Если Host/UserName/Password пусты или Port вне 1…65535, регистрируется DisabledMailSender, "
        "хост стартует, в лог: «Mail notifications are disabled. {Reason} Backend will continue without sending email». "
        "Вызов SendAsync при выключенной почте не ставит команду и пишет Warning. "
        "SMTP задан — в лог «Mail notifications enabled». "
        "Письмо диспетчерам о новом событии по-прежнему ставит WebAgent; Backend ставит письмо полевому оператору при назначении.",
    )
    add_paragraph(
        document,
        "Последовательность назначения такова. EventDeskService в одной EF-транзакции пишет AssignedEmployeeId, статус, историю "
        "и закрывает pending-заявки. SaveChanges завершается. Затем NotifyOperatorAssignedAsync. "
        "Если email оператора без «@» (seed-оператор «2»), письмо пропускается с Warning — назначение уже свершилось. "
        "Иначе SendAsync → SendLocal. Исключение SMTP-очереди ловится: назначение не откатывается, ошибка в лог. "
        "Так локальная транзакция стола отделена от распределённой (очередь + SMTP) доставки письма.",
    )

    add_heading(document, "7.3. Recoverability — политика повторов", 2)
    add_paragraph(
        document,
        "Для обычных сообщений действуют ImmediateRetries и DelayedRetries из ServiceBus "
        "(по конфигурации 3 немедленных и 3 отложенных с шагом DelayedRetrySeconds). "
        "Для SendMailCommand политика своя: UseMailRecoverability. "
        "Пока DelayedDeliveriesPerformed < Mail:RetryCount (по умолчанию 10), сообщение откладывается на "
        "RetrySeconds × (номер попытки) секунд. После исчерпания — MoveToError в error-очередь. "
        "Обработчик каждый раз заново открывает SMTP (MailKit, порт 587 StartTls или 465 SslOnConnect), "
        "аутентифицируется и отправляет MIME. "
        "Это и есть распределённая надёжность на стороне Backend: письмо либо уйдёт, либо окажется в error-очереди, "
        "но стол событий от SMTP не зависит.",
    )
    add_table(
        document,
        ["Шаг", "Где выполняется", "Атомарность"],
        [
            ["Назначение / статус / заявка", "EF, бизнес-БД, HTTP-запрос JWT", "Одна локальная транзакция SaveChanges"],
            ["DeskChanged", "SignalR in-process после commit", "Не транзакция; повтор клиент делает GET"],
            ["SendMailCommand", "SQL-транспорт endpoint BackendApplication", "Outbox/очередь NServiceBus, SendLocal"],
            ["SMTP MailKit", "SendMailHandler", "Повторы recoverability; после лимита — error queue"],
            ["Сдача события Agent → Backend", "HTTPS EventsReader", "Идемпотентный insert; сага повторов — на Agent"],
        ],
        col_widths=[4.2, 6.0, 6.8],
    )
    add_caption(document, "Таблица 8. Границы транзакций")
    add_paragraph(
        document,
        "Итог: между WebAgent и Backend нет распределённой транзакции. Есть идемпотентный HTTP и общая бизнес-таблица. "
        "Между записью назначения и письмом оператору нет DTC. Есть локальный commit и отдельная очередь. "
        "NServiceBus на сервере — не «шина всей системы», а транспорт побочных эффектов почты с явной политикой повторов.",
    )

    add_heading(document, "8. Функции и алгоритмы работы", 1)
    add_heading(document, "8.1. Конвейер появления события на панели", 2)
    add_bullet(document, "WebAgent после геокодирования вызывает POST /api/EventsReader/NewEvent с X-Api-Key.")
    add_bullet(document, "ApiKeyAuthenticationHandler сверяет ключ; иначе 401.")
    add_bullet(document, "Проверка EventId, SourceId, координат; иначе 400.")
    add_bullet(document, "AddEventMessageIfMissingAsync вставляет Received/Normal или пропускает дубль.")
    add_bullet(document, "DeskChanged(event) после 200 — и на insert, и на skip. Angular диспетчера debounce-reload GET /api/Panels/Manager.")
    add_bullet(document, "В снимке событие с координатами, notice «אירוע חדש», без исполнителя.")
    add_bullet(document, "Параллельно диспетчер мог получить письмо от WebAgent — панель и почта независимы.")
    add_bullet(document, "Оператор в сети: PresenceHub → PresenceChanged → Online в списке Operators.")

    add_heading(document, "8.2. Назначение и передача", 2)
    add_paragraph(
        document,
        "Assign разрешён только для Received без AssignedEmployeeId. Исполнитель — активный FieldOperator. "
        "Иначе 409 / 400. "
        "AssignToOperatorAsync ставит AssignedEmployeeId, статус Assigned, историю, "
        "все pending-заявки по событию: заявка выбранного оператора — Accepted, остальные — Rejected. "
        "Затем письмо оператору (иврит-тема «שויך אליך אירוע», тело с id, заголовком, адресом, координатами, статусом "
        "и deep link {Frontend:PublicUrl}/#/operator/event/{EventId}) "
        "и DeskChanged(event). "
        "Transfer требует, чтобы событие уже было назначено и новый оператор был другим; статус события сохраняется "
        "(передавать можно InProgress). Комментарий истории — «Transferred to {Name}». Письмо уходит новому исполнителю.",
    )
    add_paragraph(
        document,
        "Accept заявки — тот же AssignToOperatorAsync, если событие всё ещё свободно. "
        "Reject только меняет статус заявки и шлёт DeskChanged(claim). "
        "Claim оператора: событие свободно, повторной pending-заявки этого человека нет; иначе 409.",
    )

    add_heading(document, "8.3. Статусы, приоритет, комментарий, завершение", 2)
    add_paragraph(
        document,
        "Граф переходов живёт в EventTransitions (DomainModel.Implementation) — это state machine события. "
        "CanMove описывает полный граф: Received → Assigned|Closed|Cancelled; Assigned → InProgress|Closed|Cancelled; "
        "InProgress → AwaitingInfo|Closed|Cancelled; AwaitingInfo → InProgress|Closed|Cancelled; терминальные Closed и Cancelled "
        "не имеют выхода. OperatorCanMove — подмножество полевого оператора: Assigned → InProgress, "
        "InProgress → AwaitingInfo, AwaitingInfo → InProgress. Иной переход — 409. "
        "Событие должно быть назначено именно этому оператору (иначе 403) и не быть терминальным (иначе 409). "
        "Приоритет меняет только менеджер: Low / Normal / High, история с комментарием «Priority changed to …», статус не меняется. "
        "Комментарий оператора пишется в EventHistories без смены статуса, длина 1…2000. "
        "Close и Cancel — терминальные статусы от менеджера; после них событие исчезает из текущего снимка панели.",
    )
    add_table(
        document,
        ["Статус", "Значение", "Кто меняет", "Где виден"],
        [
            ["Received (1)", "Принято, не назначено", "Agent (insert)", "Менеджер; FreeEvents оператора"],
            ["Assigned (2)", "Назначен оператор", "Менеджер (assign / accept)", "Менеджер; панель назначенного"],
            ["InProgress (3)", "В работе", "Оператор", "Менеджер; панель назначенного"],
            ["AwaitingInfo (4)", "Ждёт сведений", "Оператор", "Менеджер; панель назначенного"],
            ["Closed (5)", "Закрыто", "Менеджер", "Не в текущем снимке"],
            ["Cancelled (6)", "Отменено", "Менеджер", "Не в текущем снимке"],
        ],
        col_widths=[3.4, 3.8, 4.4, 5.4],
    )
    add_caption(document, "Таблица 9. Жизненный цикл события на Backend")

    add_heading(document, "8.4. Сотрудники", 2)
    add_paragraph(
        document,
        "Seed при пустой таблице Employees создаёт диспетчера dispatcher.EventManagement@gmail.com (пароль «1») "
        "и полевого оператора с email «2» (пароль «2»). "
        "Legacy-диспетчер с email «1» при старте переименовывается на почтовый адрес. "
        "После seed все статусы сбрасываются в Offline. "
        "Админка GET/POST/PUT /api/Employees позволяет заводить людей без перезапуска. "
        "Email уникален. Пароль хешируется Hasher. "
        "Нельзя снять последнего активного Manager (деактивация или смена типа) — 409: система не должна остаться без диспетчера. "
        "После create/update уходит DeskChanged(staff).",
    )

    add_heading(document, "8.5. Инициализация базы", 2)
    add_paragraph(
        document,
        "Repository.EnsureDatabaseAsync: если каталога нет — Create, если таблиц нет — CreateTables. "
        "Затем патчи: колонка EventMessages.AssignedEmployeeId и FK на Employees, если её ещё нет; "
        "снятие уникального индекса IX_EventSources_SourceType, чтобы в каталоге могли жить несколько источников одного типа. "
        "EnsureEventSourcesAsync дописывает seed-строки (Web и Other) и не удаляет остальные источники. "
        "SaveChanges фиксирует seed.",
    )

    add_heading(document, "9. Модель данных, которой пользуется Backend", 1)
    add_table(
        document,
        ["Таблица", "Ключевые поля", "Роль на сервере"],
        [
            ["Employees", "Email unique, PasswordHash, EmployeeType, EmployeeStatus, IsActive", "Login, роли JWT, presence, админка, назначение"],
            ["EventSources", "Id PK, Name, SourceType (не unique)", "Каталог источников; несколько строк одного типа допустимы"],
            ["EventMessages", "EventId PK, Lat/Lon, Status, Priority, AssignedEmployeeId", "Снимок панели и команды стола"],
            ["EventHistories", "EventId, EmployeeId, StatusBefore/After, Comment", "Лента события, комментарии, смена приоритета"],
            ["EventClaimRequests", "EventId, EmployeeId, Pending/Accepted/Rejected", "Заявка оператора, разбор менеджером"],
        ],
        col_widths=[3.6, 7.0, 6.4],
    )
    add_caption(document, "Таблица 10. Бизнес-таблицы")

    add_heading(document, "10. Наблюдаемость, логи и тесты", 1)
    add_paragraph(
        document,
        "Serilog пишет logs/backend-.log, rollingInterval = Day, retainedFileCountLimit = 10. "
        "HTTP дополнительно идёт через UseSerilogRequestLogging. "
        "В лог попадают режим Hosting, состояние почты, «already exists» / «was missing», отказ SourceId, "
        "назначение, пропуск письма без «@».",
    )
    add_paragraph(
        document,
        "Health checks совпадают с WebAgent: self, database (CanConnectAsync к SqlConnection), disk, memory, network. "
        "JSON — GET /health, страница — GET /health-ui. Без JWT, в Test и в Production. "
        "HealthChecks.UI хранит историю в InMemory внутри процесса; коллектор ходит in-process "
        "(UseRelativeApiPath = false, InProcessHealthCheckHandler, пакет IdentityModel).",
    )
    add_figure(document, "health-ui.png", "Рисунок 1. Страница /health-ui BackendApplication")
    add_paragraph(
        document,
        "Автотесты state machine — проект FieldEventManagementSystem.DomainModel.Tests: полная матрица CanMove / OperatorCanMove "
        "по всем парам EventStatus, запрет пропуска Received→InProgress, отсутствие выхода из Closed/Cancelled, "
        "оператор не закрывает и не отменяет. BackendApplication.Tests (xUnit, InMemory EF) проверяет, что стол реально "
        "применяет эту машину: назначение, письмо, 409 на повторный assign, разрешённый Assigned→InProgress с записью истории, "
        "запрет skip и close от оператора, close менеджером из Received и отказ закрыть уже закрытое; "
        "снимок панели содержит координаты; создание сотрудника и запрет снять последнего менеджера; "
        "PresenceService с моком IHubContext — соединение попадает в employee:{id} и role:*, "
        "деактивация снимает обе группы, повторная активация возвращает employee:{id}.",
    )

    add_heading(document, "10.1. Конфигурация appsettings", 2)
    add_paragraph(
        document,
        "appsettings.json и appsettings.Development.json содержат один и тот же набор ключей, в одном порядке: "
        "Logging, Serilog, AllowedHosts, Hosting, Cors, Frontend, Authentication, WebAgent, SqlConnection, ServiceBus, Mail. "
        "ASPNETCORE_ENVIRONMENT=Development подмешивает второй файл поверх первого, но Hosting:Mode в нём задан явно "
        "и не выводится из имени среды. Пустой Mode, как и любое значение кроме Test/Production, не даёт хосту стартовать.",
    )
    add_table(
        document,
        ["Файл", "Hosting:Mode", "SqlConnection / ServiceBus", "Swagger"],
        [
            [
                "appsettings.json",
                "Production",
                "Удалённый SQL (бизнес-каталог и транспортная БД очереди)",
                "Выключен",
            ],
            [
                "appsettings.Development.json",
                "Test",
                "Локальный SQL Express, те же имена каталогов FieldEventManagementSystemDB и FieldEventManagementSystemTransportDB",
                "Включён",
            ],
        ],
        col_widths=[4.4, 3.2, 6.6, 2.8],
    )
    add_caption(document, "Таблица 10а. Два файла настроек Backend")
    add_paragraph(
        document,
        "Строки подключения приведены к одному синтаксису: Server, Database, User Id, Password, Encrypt, "
        "TrustServerCertificate, MultipleActiveResultSets. "
        "Cors, Authentication (Issuer, Audience, TokenLifetimeMinutes, SigningKey) и WebAgent:ApiKey в обоих файлах совпадают: "
        "JWT и ключ Agent не зависят от режима. "
        "Mail (Host, Port, EnableSsl, UserName, Password, FromName, RetryCount, RetrySeconds) тоже общий: "
        "письмо оператору при назначении работает и в Test, и в Production. "
        "Старт без SqlConnection, без валидного Authentication, без WebAgent:ApiKey, без Cors:Origins или без Hosting:Mode — "
        "InvalidOperationException.",
    )

    add_heading(document, "11. Сводка", 1)
    add_table(
        document,
        ["Задача центрального сервера", "Как закрыто в BackendApplication"],
        [
            ["Отдельный процесс, не Agent", "Свой хост ASP.NET Core, свой endpoint NServiceBus BackendApplication"],
            ["Вход людей", "POST /api/Authentication/Login, JWT HS256, PasswordHasher, роли Manager / FieldOperator"],
            ["Вход слушателя", "POST /api/EventsReader/NewEvent, схема ApiKey, заголовок X-Api-Key, FixedTimeEquals"],
            ["Шлюз Angular (HTTP)", "Panels, Events, Claims, Operators, Employees — команды по роли из JWT sub"],
            ["Шлюз Angular (WebSocket)", "SignalR /hubs/presence: PresenceChanged и DeskChanged, токен access_token только на хабе"],
            ["Живой стол", "DeskChanged после insert Agent и после команд; клиент перечитывает снимок"],
            ["Идемпотентность события", "AddEventMessageIfMissingAsync по EventId, 200 на skip"],
            ["Письмо оператору", "После commit назначения — SendLocal SendMailCommand, SMTP MailKit, 10 отложенных повторов"],
            ["Письмо диспетчеру о новом событии", "Не Backend: остаётся сага WebAgent"],
            ["Распределённая надёжность", "Нет DTC с Agent; очередь почты отделена от EF-транзакции стола"],
            ["Админка сотрудников", "CRUD /api/Employees, нельзя снять последнего менеджера; seed — запасной вход"],
            ["Координаты на карте", "PanelEvent.Latitude/Longitude из EventMessages"],
            ["Test / Production", "Hosting:Mode; Swagger только в Test"],
            ["Наблюдаемость", "Serilog logs/backend-.log; /health и /health-ui"],
        ],
        col_widths=[6.5, 10.5],
    )
    add_caption(document, "Таблица 11. Трассировка обязанностей Backend")

    add_heading(document, "12. Заключение", 1)
    add_paragraph(
        document,
        "BackendApplication — центральный сервер людей и панелей, а не второй слушатель улицы. "
        "Авторизация разделена по субъектам: сотрудник доказывает право JWT с ролью, WebAgent — заранее известным ключом в заголовке. "
        "Angular связан двумя каналами: REST-контроллеры отдают снимок и принимают команды; SignalR держит присутствие "
        "и сообщает, что стол изменился, чтобы список событий жил без перезагрузки страницы. "
        "Связь с WebAgent — один идемпотентный HTTPS-метод на общей бизнес-базе, без общей шины саги. "
        "NServiceBus на сервере обслуживает распределённую доставку письма оператору: локальный commit стола и очередь SMTP "
        "не образуют одну транзакцию и не зависят от доступности Agent. "
        "Алгоритмы стола (назначение, заявка, статусы, приоритет, завершение, сотрудники) исполняются в процессе Backend "
        "и сразу отражаются в панелях через снимок и push. "
        "Так соблюдается граница, которую система проводит между самостоятельным слушателем и центральным сервером.",
    )

    try:
        document.save(OUTPUT)
        print(OUTPUT)
    except PermissionError:
        document.save(OUTPUT_FALLBACK)
        print(OUTPUT_FALLBACK)


if __name__ == "__main__":
    build()
