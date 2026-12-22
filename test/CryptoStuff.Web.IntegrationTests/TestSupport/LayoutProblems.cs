using Microsoft.Playwright;

namespace CryptoStuff.Web.IntegrationTests.TestSupport;

/// <summary>Finds what the responsive layout rules forbid in an open page, naming each offender.</summary>
internal static class LayoutProblems
{
    // Shared by both scripts: the controls a page shows, and how to name one.
    private const string Controls = """
        const selector = 'a[href], button, input:not([type=hidden]), select, textarea, summary, [role=button]';
        const controls = [...document.querySelectorAll(selector)]
          .filter(control => control.checkVisibility({ visibilityProperty: true }));
        const name = control => `${control.tagName.toLowerCase()} "${(control.textContent || control.name || '').trim()}"`;
        """;

    private const string SidewaysOverflowScript = $$"""
        width => {
          {{Controls}}
          const problems = [];
          const pageWidth = document.documentElement.scrollWidth;
          if (pageWidth > width) problems.push(`the page is ${pageWidth}px wide`);
          for (const control of controls) {
            const { left, right } = control.getBoundingClientRect();
            if (left < 0 || right > width) problems.push(`${name(control)} spans ${left}px to ${right}px`);
          }
          return problems;
        }
        """;

    private const string SmallControlsScript = $$"""
        () => {
          {{Controls}}
          const isInline = element => getComputedStyle(element).display === 'inline';
          const blockOf = element => isInline(element) ? blockOf(element.parentElement) : element;
          const isInRunningText = control => {
            if (!control.matches('a') || !isInline(control)) return false;
            // Text in a nested block, or hidden, is not on the link's lines.
            const block = blockOf(control);
            const texts = document.createTreeWalker(block, NodeFilter.SHOW_TEXT);
            while (texts.nextNode()) {
              const text = texts.currentNode;
              const holder = text.parentElement;
              if (text.data.trim() && !holder.closest(selector) && blockOf(holder) === block) return true;
            }
            return false;
          };
          const problems = [];
          for (const control of controls.filter(control => !isInRunningText(control))) {
            const { width, height } = control.getBoundingClientRect();
            if (width < 44 || height < 44) problems.push(`${name(control)} is ${width} x ${height}px`);
          }
          return problems;
        }
        """;

    /// <summary>
    /// The page itself when it scrolls sideways, and each control beyond an
    /// edge: what a fixed element such as the phone's bottom bar pushes out of
    /// view is cut off without making the page scroll.
    /// </summary>
    public static async Task<IReadOnlyList<string>> FindSidewaysOverflowAsync(IPage page, int width) =>
        await page.EvaluateAsync<string[]>(SidewaysOverflowScript, width);

    /// <summary>
    /// Each control smaller than 44 × 44 px. A link inside running text is
    /// exempt, as WCAG allows: the line sets its size.
    /// </summary>
    public static async Task<IReadOnlyList<string>> FindSmallControlsAsync(IPage page) =>
        await page.EvaluateAsync<string[]>(SmallControlsScript);
}
