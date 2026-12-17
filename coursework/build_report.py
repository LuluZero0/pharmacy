"""Собирает пояснительную записку ИС «Аптека» из материалов проекта."""

from pathlib import Path
from math import atan2, cos, sin, pi

from PIL import Image, ImageDraw, ImageFont
from docx import Document
from docx.enum.text import WD_ALIGN_PARAGRAPH, WD_TAB_ALIGNMENT, WD_TAB_LEADER
from docx.shared import Cm, Pt
from docx.oxml import OxmlElement
from docx.oxml.ns import qn
from docx.opc.constants import RELATIONSHIP_TYPE as RT

ROOT = Path(__file__).resolve().parent
FIGURES = ROOT / "figures"
EVIDENCE = ROOT / "evidence"
FIGURES.mkdir(exist_ok=True)


def font(size, bold=False):
    candidates = [
        Path("C:/Windows/Fonts") / ("arialbd.ttf" if bold else "arial.ttf"),
        Path("/usr/share/fonts/truetype/dejavu") / ("DejaVuSans-Bold.ttf" if bold else "DejaVuSans.ttf"),
        Path("/System/Library/Fonts/Supplemental") / ("Arial Bold.ttf" if bold else "Arial.ttf"),
    ]
    for path in candidates:
        if path.exists():
            return ImageFont.truetype(str(path), size)
    return ImageFont.load_default(size=size)


def diagram(width, height):
    image = Image.new("RGB", (width, height), "#ffffff")
    return image, ImageDraw.Draw(image)


def box(draw, bounds, title, lines=()):
    draw.rounded_rectangle(bounds, radius=18, fill="#edf5ed", outline="#39755c", width=3)
    x1, y1, x2, y2 = bounds
    title_font = font(27, True)
    body_font = font(22)
    draw.text(((x1 + x2) / 2, y1 + 18), title, font=title_font, fill="#164b38", anchor="ma")
    for index, line in enumerate(lines):
        draw.text(((x1 + x2) / 2, y1 + 57 + 29 * index), line,
                  font=body_font, fill="#273c32", anchor="ma")


def arrow(draw, points):
    draw.line(points, fill="#39755c", width=4, joint="curve")
    x, y = points[-1]
    px, py = points[-2]
    angle = atan2(y - py, x - px)
    head = [(x, y)]
    for offset in (-pi / 6, pi / 6):
        head.append((x - 15 * cos(angle + offset), y - 15 * sin(angle + offset)))
    draw.polygon(head, fill="#39755c")


def make_figures():
    image, draw = diagram(1400, 460)
    arrow(draw, [(250, 230), (340, 230)])
    arrow(draw, [(610, 230), (675, 230), (675, 105), (740, 105)])
    arrow(draw, [(610, 230), (675, 230), (675, 345), (740, 345)])
    arrow(draw, [(1030, 345), (1110, 345)])
    arrow(draw, [(885, 285), (885, 170)])
    box(draw, (20, 165, 250, 295), "Роли", ["Посетитель", "Сотрудник"])
    box(draw, (340, 165, 610, 295), "Web", ["MVC и Razor", "Identity"])
    box(draw, (740, 40, 1030, 170), "Domain", ["Правила учёта"])
    box(draw, (740, 285, 1030, 415), "Infrastructure", ["EF Core", "Транзакции"])
    box(draw, (1110, 285, 1380, 415), "Хранилище", ["SQLite", "PostgreSQL"])
    image.save(FIGURES / "architecture.png")

    image, draw = diagram(1400, 530)
    arrow(draw, [(700, 125), (700, 168), (300, 168), (300, 205)])
    arrow(draw, [(700, 125), (700, 168), (1040, 168), (1040, 205)])
    arrow(draw, [(300, 320), (300, 365), (620, 365), (620, 395)])
    arrow(draw, [(1040, 320), (1040, 365), (770, 365), (770, 395)])
    arrow(draw, [(1180, 265), (1240, 265), (1240, 395)])
    box(draw, (545, 15, 855, 125), "Товар", ["Название, цена"])
    box(draw, (95, 205, 505, 320), "Партия", ["Серия, срок, остаток"])
    box(draw, (835, 205, 1180, 320), "Бронь", ["Количество, цена, статус"])
    box(draw, (490, 395, 900, 515), "Выделение", ["Бронь, партия, количество"])
    box(draw, (1085, 395, 1380, 515), "Выдача", ["Бронь, сумма, время"])
    image.save(FIGURES / "data-model.png")

    image, draw = diagram(1400, 360)
    arrow(draw, [(345, 105), (525, 105)])
    arrow(draw, [(875, 105), (1055, 105)])
    arrow(draw, [(185, 155), (185, 260), (525, 260)])
    arrow(draw, [(700, 155), (700, 215)])
    box(draw, (25, 55, 345, 155), "Новая", ["Удержание"])
    box(draw, (525, 55, 875, 155), "Подтверждена", ["Ожидает выдачи"])
    box(draw, (1055, 55, 1380, 155), "Выдана", ["Списание"])
    box(draw, (525, 215, 875, 325), "Отменена", ["Освобождение"])
    image.save(FIGURES / "states.png")


def add_page_field(paragraph):
    paragraph.alignment = WD_ALIGN_PARAGRAPH.CENTER
    run = paragraph.add_run()
    begin = OxmlElement("w:fldChar")
    begin.set(qn("w:fldCharType"), "begin")
    instruction = OxmlElement("w:instrText")
    instruction.set(qn("xml:space"), "preserve")
    instruction.text = " PAGE "
    end = OxmlElement("w:fldChar")
    end.set(qn("w:fldCharType"), "end")
    run._r.extend([begin, instruction, end])


def add_link(paragraph, text, url):
    relationship = paragraph.part.relate_to(url, RT.HYPERLINK, is_external=True)
    link = OxmlElement("w:hyperlink")
    link.set(qn("r:id"), relationship)
    run = OxmlElement("w:r")
    properties = OxmlElement("w:rPr")
    underline = OxmlElement("w:u")
    underline.set(qn("w:val"), "single")
    properties.append(underline)
    run.append(properties)
    value = OxmlElement("w:t")
    value.text = text
    run.append(value)
    link.append(run)
    paragraph._p.append(link)


def build():
    make_figures()
    document = Document()
    section = document.sections[0]
    section.page_width = Cm(21)
    section.page_height = Cm(29.7)
    section.left_margin = Cm(3)
    section.right_margin = Cm(1.5)
    section.top_margin = Cm(2)
    section.bottom_margin = Cm(2)
    section.different_first_page_header_footer = True
    add_page_field(section.footer.paragraphs[0])

    normal = document.styles["Normal"]
    normal.font.name = "Times New Roman"
    normal.font.size = Pt(14)
    normal.paragraph_format.line_spacing = 1.5
    normal.paragraph_format.first_line_indent = Cm(1.25)
    normal.paragraph_format.space_after = Pt(0)
    normal.paragraph_format.alignment = WD_ALIGN_PARAGRAPH.JUSTIFY
    for name in ("Title", "Heading 1", "Heading 2", "Caption"):
        style = document.styles[name]
        style.font.name = "Times New Roman"
        fonts = style.element.get_or_add_rPr().rFonts
        for attribute in ("asciiTheme", "hAnsiTheme", "eastAsiaTheme", "cstheme"):
            fonts.attrib.pop(qn("w:" + attribute), None)
        for attribute in ("ascii", "hAnsi", "eastAsia", "cs"):
            fonts.set(qn("w:" + attribute), "Times New Roman")
        style.font.color.rgb = None
        style.font.size = Pt(14 if name != "Caption" else 12)
        style.font.bold = name != "Caption"
        style.paragraph_format.first_line_indent = Cm(0)
        style.paragraph_format.space_before = Pt(0)
        style.paragraph_format.space_after = Pt(8)
        style.paragraph_format.line_spacing = 1.5 if name != "Caption" else 1.0

    def title(text):
        p = document.add_paragraph(style="Heading 1")
        p.alignment = WD_ALIGN_PARAGRAPH.CENTER
        p.add_run(text)

    def para(text):
        document.add_paragraph(text)

    def picture(path, caption, width=15.8):
        p = document.add_paragraph()
        p.paragraph_format.first_line_indent = Cm(0)
        p.alignment = WD_ALIGN_PARAGRAPH.CENTER
        p.add_run().add_picture(str(path), width=Cm(width))
        p = document.add_paragraph(caption, style="Caption")
        p.alignment = WD_ALIGN_PARAGRAPH.CENTER

    def next_page(heading):
        document.add_page_break()
        title(heading)

    p = document.add_paragraph()
    p.alignment = WD_ALIGN_PARAGRAPH.CENTER
    p.paragraph_format.first_line_indent = Cm(0)
    p.paragraph_format.space_before = Pt(95)
    r = p.add_run("КУРСОВОЙ ПРОЕКТ")
    r.bold = True
    r.font.size = Pt(18)
    p = document.add_paragraph()
    p.alignment = WD_ALIGN_PARAGRAPH.CENTER
    p.paragraph_format.first_line_indent = Cm(0)
    p.paragraph_format.space_before = Pt(28)
    p.add_run("Информационная система «Аптека»").bold = True
    p = document.add_paragraph("Пояснительная записка")
    p.alignment = WD_ALIGN_PARAGRAPH.CENTER
    p.paragraph_format.first_line_indent = Cm(0)
    p = document.add_paragraph()
    p.alignment = WD_ALIGN_PARAGRAPH.RIGHT
    p.paragraph_format.first_line_indent = Cm(0)
    p.paragraph_format.space_before = Pt(80)
    p.add_run("Выполнила\nКосихина Ксения Андреевна\nГруппа ИПС511-9\n3 семестр")
    p = document.add_paragraph("2026")
    p.alignment = WD_ALIGN_PARAGRAPH.CENTER
    p.paragraph_format.first_line_indent = Cm(0)
    p.paragraph_format.space_before = Pt(70)

    next_page("Содержание")
    for page, line in enumerate([
        "1. Введение и предметная область",
        "2. Требования к системе",
        "3. Архитектура приложения",
        "4. Модель данных",
        "5. Алгоритмы бронирования и выдачи",
        "6. Публичный интерфейс",
        "7. Кабинет сотрудника",
        "8. Проверка и приёмка",
        "9. Запуск и ограничения",
        "Заключение",
        "Список источников",
    ], start=3):
        p = document.add_paragraph(line)
        p.paragraph_format.first_line_indent = Cm(0)
        p.paragraph_format.tab_stops.add_tab_stop(Cm(16.5), WD_TAB_ALIGNMENT.RIGHT, WD_TAB_LEADER.DOTS)
        p.add_run("\t" + str(min(page, 12)))

    next_page("1. Введение и предметная область")
    para("Цель проекта — разработать учебную веб-систему учёта аптечного ассортимента и бронирования товаров для самовывоза. Система показывает доступные упаковки, принимает заявку посетителя и помогает сотруднику обработать её.")
    para("Товар описывает наименование, категорию, форму выпуска и цену упаковки. Партия содержит серию, срок годности и количество. Один товар может поступать несколькими партиями с разными сроками.")
    para("Посетитель выбирает товар и указывает контакты для связи по брони. Сотрудник подтверждает заявку, отменяет её или отмечает выдачу. Журнал сохраняет сумму и время выдачи.")
    para("Разделение товара и партии позволяет учитывать поступления одного наименования с разными сроками годности. Доступный остаток равен количеству упаковок за вычетом удержанных. Истёкшие партии в расчёт не входят.")
    para("Проект использует вымышленные данные. Назначение лечения, проверка рецептов и онлайн-оплата находятся за пределами учебной модели.")

    next_page("2. Требования к системе")
    para("Каталог должен поддерживать поиск по наименованию и форме выпуска, фильтрацию по категории и сортировку по цене. В карточке показываются цена и доступное количество упаковок.")
    para("Форма бронирования проверяет имя, телефон, количество и согласие на обработку контактов для заявки. При создании система повторно проверяет остаток и фиксирует цену.")
    para("Доступ к контактам и операциям выдачи получает сотрудник после входа. Формы изменения данных защищены токеном от межсайтовых запросов. Истёкшие партии исключаются из доступного остатка.")
    para("Критерии приёмки включают создание брони, подтверждение, выдачу, проверку журнала и повторный запуск с сохранением данных. Полный перечень требований приведён в файле docs/requirements.md.")
    para("При нехватке товара система сохраняет форму для исправления. При одновременном изменении остатка пользователь получает сообщение о конфликте и может повторить попытку.")

    next_page("3. Архитектура приложения")
    para("Web-приложение построено на ASP.NET Core MVC. Контроллеры обрабатывают запросы, представления формируют страницы, а правила изменения остатков находятся в доменной модели.")
    picture(FIGURES / "architecture.png", "Рисунок 1 — Архитектура приложения")
    para("Слой Infrastructure использует Entity Framework Core и контекст базы данных. Локальный режим разработки создаёт SQLite-базу. Для PostgreSQL предусмотрена отдельная миграция.")
    para("Вход реализован средствами ASP.NET Core Identity. Роль Staff открывает доступ к кабинету. Учётные данные задаются в окружении и не входят в репозиторий.")
    para("Контроллер каталога отвечает за поиск и приём формы. Сервис бронирования управляет транзакциями и выделениями. Контроллер сотрудника вызывает этот сервис при подтверждении, отмене и выдаче.")

    next_page("4. Модель данных")
    para("Бронь относится к одному товару. Выделение связывает бронь с одной или несколькими партиями. Запись выдачи относится к одной брони и содержит идентификатор сотрудника.")
    picture(FIGURES / "data-model.png", "Рисунок 2 — Связи основных сущностей")
    para("Цена хранится целым числом копеек. Поле версии партии и брони используется при конкурентном обновлении. Уникальный индекс записи выдачи препятствует повторной выдаче одной брони.")

    next_page("5. Алгоритмы бронирования и выдачи")
    para("При бронировании система выбирает годные партии по возрастанию срока. Если доступного количества недостаточно, бронь не создаётся. Иначе нужные упаковки удерживаются в транзакции.")
    picture(FIGURES / "states.png", "Рисунок 3 — Переходы состояний брони")
    para("Подтверждение сохраняет удержание. Отмена освобождает упаковки. При выдаче система проверяет срок всех выделенных партий, списывает количество и записывает операцию в журнал.")
    para("Цена фиксируется при создании брони. Изменение цены товара влияет только на последующие бронирования.")
    para("Годность проверяется по дате UTC. Последний день срока включён в допустимый период. Если хотя бы одна выделенная партия просрочена, выдача блокируется, а сотрудник может отменить бронь.")

    next_page("6. Публичный интерфейс")
    para("Главная страница содержит поиск, фильтры и карточки товаров. Интерфейс адаптируется к ширине экрана. Данные в карточках отображаются из текущих годных остатков.")
    picture(EVIDENCE / "catalog.png", "Рисунок 4 — Каталог товаров")
    para("После перехода в карточку посетитель вводит контактные данные и количество. При успешной отправке отображается номер брони.")

    next_page("7. Кабинет сотрудника")
    para("Сотрудник видит список броней, партии и товары. Для новой брони доступны подтверждение и отмена. После подтверждения можно зарегистрировать выдачу.")
    picture(EVIDENCE / "staff.png", "Рисунок 5 — Кабинет сотрудника")
    para("Журнал выдачи показывает номер брони, товар, сумму, время UTC и сотрудника. Контакты посетителя доступны только в защищённом кабинете.")

    next_page("8. Проверка и приёмка")
    para("Проверены доменные ограничения, распределение по партиям, отмена, выдача и отказ при истёкшем сроке. Интеграционный HTTP-тест проходит путь от создания брони до журнала и проверяет защиту формы.")
    para("Локальный прогон 17 декабря 2026 года завершился успешно. Пройдено 14 тестов, включая проверку PostgreSQL 17 и HTTP-сценарий SQLite. Миграция PostgreSQL применена дважды. Второй запуск не внёс изменений.")
    para("Дополнительно в Chromium проверены поиск, карточка, вход сотрудника, создание товара и партии, изменение цены и выдача. На ширине 390 пикселей горизонтальная прокрутка каталога отсутствовала.")
    para("Конфигурация GitHub Actions предусматривает сборку Release, тесты и проверку миграций на PostgreSQL 18. Результат удалённого запуска отображается в разделе Actions репозитория.")
    para("HTTP-тест использует отдельную SQLite-базу и тестовую учётную запись. Проверка PostgreSQL запускается при заданной строке подключения к выделенной тестовой базе.")

    next_page("9. Запуск и ограничения")
    para("Для запуска нужны Git и .NET 10 SDK. После восстановления пакетов выполнить dotnet run --project sources/Pharmacy.Web. Адрес локального сайта указан в профиле запуска.")
    para("Для входа в учебный кабинет перед запуском задать переменные Staff__Username и Staff__Password. Пароль должен содержать не менее 12 символов, буквы разного регистра, цифру и специальный символ.")
    para("Для PostgreSQL задаётся строка ConnectionStrings__Pharmacy. Миграции применяются командой dotnet ef database update с указанием проектов Infrastructure и Web. Порядок приведён в README.")
    para("Система требует дополнительной проверки перед реальной эксплуатацией. В учебной версии отсутствуют рецептурный отпуск, оплата, интеграции с внешними реестрами и регламент удаления персональных данных.")

    next_page("Заключение")
    para("Разработана учебная система каталога и учёта бронирований. Реализованы учёт партий по срокам годности, фиксация цены, защищённый кабинет и журнал выдачи.")
    para("Проверки подтвердили работу основного сценария на SQLite и PostgreSQL. Документация содержит требования, модель данных, инструкции запуска и протокол приёмки.")
    title("Список источников")
    for source, url in [
        ("ГОСТ 34.602-2020. Техническое задание на создание автоматизированной системы.", "https://protect.gost.ru/gost/details/5876f733-ee91-431a-8cb6-9e02ea2436ac"),
        ("ГОСТ 19.404-79. Пояснительная записка. Требования к содержанию и оформлению.", "https://protect.gost.ru/gost/details/0db608d7-ffa8-41e4-b58b-e406b308b92a"),
        ("Материалы проекта ИС «Аптека». Документы docs и исходный код sources.", None),
    ]:
        p = document.add_paragraph()
        p.paragraph_format.first_line_indent = Cm(0)
        p.alignment = WD_ALIGN_PARAGRAPH.LEFT
        if url:
            add_link(p, source, url)
        else:
            p.add_run(source)

    document.core_properties.title = "Информационная система «Аптека»"
    document.core_properties.author = "Косихина Ксения Андреевна"
    document.save(ROOT / "Пояснительная-записка-Аптека.docx")


if __name__ == "__main__":
    build()
