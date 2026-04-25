# ER-диаграмма АИС «Клиника»

## Сущности и связи

```
┌─────────────────────────┐          ┌────────────────────────┐
│         Users           │  1 ── 1  │        Doctors         │
│─────────────────────────│──────────│────────────────────────│
│ PK  Id            INT   │          │ PK  Id          INT    │
│     Login         NV 64 │          │ FK  UserId      INT ───┼──┐
│     PasswordHash  NV256 │          │     LastName    NV 100 │  │
│     FullName      NV256 │          │     FirstName   NV 100 │  │
│     Role          INT   │          │     MiddleName  NV 100 │  │
│     IsActive      BIT   │          │     Specialization NV128│  │
│     CreatedAt     DT2   │          │     Phone       NV 32  │  │
│     UpdatedAt     DT2?  │          │     Cabinet     NV 16  │  │
└─────────────────────────┘          │     ExperienceYears INT│  │
                                     │     CreatedAt   DT2    │  │
                                     │     UpdatedAt   DT2?   │  │
                                     └────────────────────────┘  │
                                                                 │
┌─────────────────────────┐                                      │
│        Patients         │                                      │
│─────────────────────────│                                      │
│ PK  Id            INT   │                                      │
│     LastName     NV 100 │  ┌──────────────────────────┐        │
│     FirstName    NV 100 │  │      Appointments        │        │
│     MiddleName   NV 100 │  │──────────────────────────│        │
│     BirthDate    DATE   │  │ PK  Id             INT   │        │
│     Gender        INT   │  │ FK  PatientId      INT ──┼──┐     │
│     Phone        NV 32  │  │ FK  DoctorId       INT ──┼──┼─────┘
│     Email       NV 128? │  │ FK  MedicalServiceId INT─┼──┼──┐
│     Address    NV 512?  │  │     AppointmentDate DT2  │  │  │
│     PolicyNumber NV 32  │◄─┤     Status         INT   │  │  │
│     Notes       NV …?   │1:N│     Notes      NV 1024? │  │  │
│     CreatedAt    DT2    │  │     CreatedAt     DT2    │  │  │
│     UpdatedAt    DT2?   │  │     UpdatedAt     DT2?   │  │  │
└─────────────────────────┘  └──────────────────────────┘  │  │
         ▲                              ▲                  │  │
         │ 1:N                          │ 1:1              │  │
         │                              │                  │  │
         │                   ┌──────────────────────────┐  │  │
         │                   │         Visits           │  │  │
         │                   │──────────────────────────│  │  │
         │                   │ PK  Id             INT   │  │  │
         └───────────────────┤ FK  PatientId      INT   │  │  │
                             │ FK  DoctorId       INT   │  │  │
                             │ FK  AppointmentId  INT   │  │  │
                             │     VisitDate      DT2   │  │  │
                             │     Complaints   NV 2048 │  │  │
                             │     Diagnosis    NV 2048 │  │  │
                             │     Prescription NV 4096?│  │  │
                             │     Recommendations NV…  │  │  │
                             │     CreatedAt     DT2    │  │  │
                             │     UpdatedAt     DT2?   │  │  │
                             └──────────────────────────┘  │  │
                                                           │  │
                             ┌──────────────────────────┐  │  │
                             │    MedicalServices       │  │  │
                             │──────────────────────────│  │  │
                             │ PK  Id             INT   │  │  │
                             │     Name         NV 256  │◄─┼──┘
                             │     Description NV 1024? │  │
                             │     Price   DECIMAL(18,2)│  │
                             │     DurationMinutes INT  │  │
                             │     IsActive       BIT   │  │
                             │     CreatedAt     DT2    │  │
                             │     UpdatedAt     DT2?   │  │
                             └──────────────────────────┘  │
                                                           │
                             (Patients — то же, что выше)  │
                                                           │
(NV = NVARCHAR, DT2 = DATETIME2)                           │
                                                           │
```

## Связи (Relationships)

| Источник       | Тип   | Назначение       | Кардинальность | Описание |
|----------------|-------|------------------|----------------|----------|
| Users          | 1 ─ 1 | Doctors          | один-к-одному  | у врача одна учётная запись |
| Patients       | 1 ─ N | Appointments     | один-ко-многим | пациент имеет много записей |
| Doctors        | 1 ─ N | Appointments     | один-ко-многим | у врача много приёмов |
| MedicalServices| 1 ─ N | Appointments     | один-ко-многим | услуга выбирается в записи |
| Appointments   | 1 ─ 1 | Visits           | один-к-одному  | после приёма создаётся визит |
| Patients       | 1 ─ N | Visits           | один-ко-многим | история посещений пациента |
| Doctors        | 1 ─ N | Visits           | один-ко-многим | история приёмов врача |

## Индексы
- `Users.Login` — UNIQUE (логин уникален)
- `Patients.PolicyNumber` — UNIQUE
- `Patients (LastName, FirstName)` — для быстрого поиска
- `Appointments (DoctorId, AppointmentDate)` — для расписания врача

## Правила каскадирования
Все внешние ключи используют `DeleteBehavior.Restrict` — нельзя удалить пациента,
если у него есть записи/посещения, это требование целостности медицинских данных.
