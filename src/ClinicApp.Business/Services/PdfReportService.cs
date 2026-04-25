using ClinicApp.Business.DTOs;
using ClinicApp.Business.Exceptions;
using ClinicApp.Domain.Enums;
using ClinicApp.Domain.Interfaces;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace ClinicApp.Business.Services;

/// <summary>
/// Формирует PDF-отчёт «История болезни пациента».
/// Собирает данные через репозитории (пациент + все его визиты + врачи + услуги),
/// затем строит документ через QuestPDF.
/// </summary>
public class PdfReportService : IPdfReportService
{
    private readonly IUnitOfWork _uow;

    // Цвета фирменного стиля — совпадают с UI-палитрой.
    private const string BrandPrimary = "#2563EB";
    private const string BrandAccent  = "#14B8A6";
    private const string TextSecondary = "#64748B";
    private const string BorderSubtle  = "#E5E7EB";

    public PdfReportService(IUnitOfWork uow) => _uow = uow;

    public async Task GeneratePatientHistoryAsync(int patientId, string outputPath)
    {
        var patient = await _uow.Patients.GetByIdAsync(patientId)
            ?? throw new NotFoundException("Patient", patientId);

        var visits       = (await _uow.Visits.FindAsync(v => v.PatientId == patientId)).ToList();
        var doctors      = (await _uow.Doctors.GetAllAsync()).ToList();
        var services     = (await _uow.MedicalServices.GetAllAsync()).ToList();
        var appointments = (await _uow.Appointments.GetAllAsync()).ToList();

        var report = new PatientHistoryReport
        {
            PatientFullName = patient.FullName,
            BirthDate       = patient.BirthDate,
            Gender          = patient.Gender == Gender.Male ? "Мужской" : "Женский",
            Phone           = patient.Phone,
            PolicyNumber    = patient.PolicyNumber,
            Visits = visits
                .OrderByDescending(v => v.VisitDate)
                .Select(v =>
                {
                    var doc = doctors.FirstOrDefault(d => d.Id == v.DoctorId);
                    var app = appointments.FirstOrDefault(a => a.Id == v.AppointmentId);
                    var srv = app is null ? null : services.FirstOrDefault(s => s.Id == app.MedicalServiceId);
                    return new VisitRecord
                    {
                        VisitDate       = v.VisitDate,
                        DoctorName      = doc?.FullName ?? "—",
                        Specialization  = doc?.Specialization ?? "",
                        ServiceName     = srv?.Name ?? "—",
                        Complaints      = v.Complaints,
                        Diagnosis       = v.Diagnosis,
                        Prescription    = v.Prescription,
                        Recommendations = v.Recommendations
                    };
                })
                .ToList()
        };

        // QuestPDF требует, чтобы работа с документом шла синхронно.
        // Генерация сама по себе быстрая — оборачиваем в Task.Run для неблокирующего UI.
        await Task.Run(() => BuildDocument(report).GeneratePdf(outputPath));
    }

    private static Document BuildDocument(PatientHistoryReport r) =>
        Document.Create(doc =>
        {
            doc.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(36);
                page.DefaultTextStyle(t => t.FontSize(11).FontFamily(Fonts.Calibri));
                page.PageColor(Colors.White);

                page.Header().Element(c => ComposeHeader(c, r));
                page.Content().Element(c => ComposeContent(c, r));
                page.Footer().Element(ComposeFooter);
            });
        });

    private static void ComposeHeader(IContainer container, PatientHistoryReport r)
    {
        container.Column(col =>
        {
            col.Item().Row(row =>
            {
                row.RelativeItem().Column(c =>
                {
                    c.Item().Text("Клиника «Здоровье»").FontSize(16).Bold().FontColor(BrandPrimary);
                    c.Item().Text("Автоматизированная информационная система").FontSize(9).FontColor(TextSecondary);
                });
                row.ConstantItem(160).AlignRight().Column(c =>
                {
                    c.Item().Text("ИСТОРИЯ БОЛЕЗНИ").FontSize(11).Bold().FontColor(BrandAccent);
                    c.Item().Text($"Сформировано: {r.GeneratedAt:dd.MM.yyyy HH:mm}").FontSize(9).FontColor(TextSecondary);
                });
            });
            col.Item().PaddingTop(6).LineHorizontal(1).LineColor(BorderSubtle);
        });
    }

    private static void ComposeContent(IContainer container, PatientHistoryReport r)
    {
        container.PaddingVertical(12).Column(col =>
        {
            col.Spacing(12);

            // Блок «Пациент»
            col.Item().Background("#F8FAFC").Padding(12).Column(info =>
            {
                info.Item().Text(r.PatientFullName).FontSize(16).Bold();
                info.Item().PaddingTop(4).Row(row =>
                {
                    row.RelativeItem().Text(t =>
                    {
                        t.Span("Дата рождения: ").FontColor(TextSecondary);
                        t.Span($"{r.BirthDate:dd.MM.yyyy}").SemiBold();
                    });
                    row.RelativeItem().Text(t =>
                    {
                        t.Span("Пол: ").FontColor(TextSecondary);
                        t.Span(r.Gender).SemiBold();
                    });
                });
                info.Item().Row(row =>
                {
                    row.RelativeItem().Text(t =>
                    {
                        t.Span("Телефон: ").FontColor(TextSecondary);
                        t.Span(r.Phone).SemiBold();
                    });
                    row.RelativeItem().Text(t =>
                    {
                        t.Span("Полис ОМС: ").FontColor(TextSecondary);
                        t.Span(r.PolicyNumber).SemiBold();
                    });
                });
            });

            col.Item().Text($"Всего посещений: {r.Visits.Count}")
                .FontSize(11).SemiBold().FontColor(BrandPrimary);

            if (r.Visits.Count == 0)
            {
                col.Item().PaddingTop(20).AlignCenter()
                    .Text("По данному пациенту ещё нет оформленных визитов.")
                    .FontColor(TextSecondary).Italic();
                return;
            }

            // Каждый визит — карточка
            foreach (var v in r.Visits)
            {
                col.Item().Border(1).BorderColor(BorderSubtle).Padding(10).Column(card =>
                {
                    card.Item().Row(row =>
                    {
                        row.RelativeItem().Text(t =>
                        {
                            t.Span($"{v.VisitDate:dd.MM.yyyy HH:mm}").Bold().FontSize(12).FontColor(BrandPrimary);
                            t.Span($"   {v.ServiceName}").FontColor(TextSecondary);
                        });
                        row.ConstantItem(220).AlignRight().Text(t =>
                        {
                            t.Span(v.DoctorName).SemiBold();
                            if (!string.IsNullOrEmpty(v.Specialization))
                                t.Span($"  ({v.Specialization})").FontColor(TextSecondary).FontSize(10);
                        });
                    });

                    card.Item().PaddingTop(6).Column(body =>
                    {
                        body.Spacing(4);
                        body.Item().Text(t =>
                        {
                            t.Span("Жалобы: ").SemiBold().FontColor(TextSecondary);
                            t.Span(v.Complaints);
                        });
                        body.Item().Text(t =>
                        {
                            t.Span("Диагноз: ").SemiBold().FontColor(TextSecondary);
                            t.Span(v.Diagnosis).SemiBold();
                        });
                        if (!string.IsNullOrWhiteSpace(v.Prescription))
                        {
                            body.Item().Text(t =>
                            {
                                t.Span("Назначения: ").SemiBold().FontColor(TextSecondary);
                                t.Span(v.Prescription);
                            });
                        }
                        if (!string.IsNullOrWhiteSpace(v.Recommendations))
                        {
                            body.Item().Text(t =>
                            {
                                t.Span("Рекомендации: ").SemiBold().FontColor(TextSecondary);
                                t.Span(v.Recommendations);
                            });
                        }
                    });
                });
            }
        });
    }

    private static void ComposeFooter(IContainer container)
    {
        container.Column(col =>
        {
            col.Item().LineHorizontal(1).LineColor(BorderSubtle);
            col.Item().PaddingTop(6).Row(row =>
            {
                row.RelativeItem().Text("Документ сформирован автоматически. АИС «Клиника Здоровье».")
                    .FontSize(8).FontColor(TextSecondary);
                row.ConstantItem(100).AlignRight().Text(t =>
                {
                    t.DefaultTextStyle(s => s.FontSize(8).FontColor(TextSecondary));
                    t.Span("Стр. ");
                    t.CurrentPageNumber();
                    t.Span(" / ");
                    t.TotalPages();
                });
            });
        });
    }
}
