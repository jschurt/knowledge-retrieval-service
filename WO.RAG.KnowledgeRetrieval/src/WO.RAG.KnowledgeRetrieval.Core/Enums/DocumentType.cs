namespace WO.RAG.KnowledgeRetrieval.Core.Enums;

/// <summary>
/// Classifies the nature/purpose of an ingested document.
/// Used to organize documents and to allow filtering searches by category.
/// It is a label, not a gate: every category is searchable in the RAG.
///
/// IMPORTANT: numeric values are assigned explicitly and must never change
/// or be reused once assigned, because they are persisted in the database.
/// Reordering the members is safe; changing a member's number is not.
/// </summary>
public enum DocumentType
{
    /// <summary>Fallback for documents that do not fit any other category.</summary>
    Other = 0,

    /// <summary>Manual describing how to use/operate a product or equipment.</summary>
    UserManual = 1,

    /// <summary>Guide describing how to install or assemble equipment.</summary>
    InstallationGuide = 2,

    /// <summary>Guide covering preventive or corrective maintenance procedures.</summary>
    MaintenanceGuide = 3,

    /// <summary>Guide for diagnosing and resolving problems.</summary>
    TroubleshootingGuide = 4,

    /// <summary>Standard Operating Procedure (SOP): the standard step-by-step of a process.</summary>
    StandardOperatingProcedure = 5,

    /// <summary>Internal policy or normative document (e.g., warranty, safety, returns).</summary>
    Policy = 6,

    /// <summary>Training material used to teach procedures or best practices.</summary>
    TrainingMaterial = 7,

    /// <summary>Technical datasheet with specifications.</summary>
    Datasheet = 8,
}
