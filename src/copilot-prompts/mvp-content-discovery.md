# MVP Content Discovery Prompt

## Primary Prompt

**Discover contents or videos created by [MVP_NAME] related to Microsoft Products. List them in a table format to include the following information:**

### Required Information Fields:
1. **Content Type** (Video, Technical Contents, Blog Post, Documentation, Tutorial, etc.)
2. **Product Type** (ex. Azure, Microsoft 365, Visual Studio, Power Platform, etc.)
3. **Learn Taxonomy** (Category classification within Microsoft Learn structure)
4. **Exact URL** of the contents
5. **Name who created a content** (Author/Creator information)
6. **When it was published** (Date: Year/Month/Date format)
7. **Content Popularity** (ex. Page views, Number of followers or Likes on the contents)
8. **Content Level** (Beginner, Intermediate, Advanced)
9. **Points** (Content Level: Beginner=100, Beginner to Intermediate=150, Intermediate=200, Intermediate to Advanced=250, Advanced=300)
10. **Summary of the contents** (Brief description of what the content covers)

### Output Format
Please present the results in a structured table with the following columns:
| Content Type | Product Type | Learn Taxonomy | URL | Creator | Published Date | Popularity | Content Level | Points | Summary |

### Additional Requirements
- **Accessibility**: Include information about captions, transcripts, and alt-text availability
- **Language**: Specify the primary language and note if multiple languages are available
- **Prerequisites**: List any required knowledge or skills
- **Learning Objectives**: What learners will achieve after consuming this content
- **Related Content**: Links to complementary materials or learning paths

### Validation Criteria
- Verify URLs are active and accessible
- Confirm authorship attribution is accurate
- Ensure publication dates are correct
- Validate content level assessments

### Example Usage
```
Discover contents or videos created by Luke Murray related to Microsoft Products. List them in a table format to include the following information...
```

### Cultural Considerations
- Respect different learning styles (visual, auditory, kinesthetic)
- Consider time zone differences for live content
- Account for regional availability of services/features
- Include cultural context where relevant

### Multilingual Support
- Identify content available in multiple languages
- Note machine translation availability
- Flag content with regional-specific information
- Consider cultural adaptations of examples

## Enhanced Analysis Prompt

**For deeper analysis, use this follow-up prompt:**

Based on the content discovered above, provide additional insights:
1. **Learning Path Integration**: How does this content fit into broader Microsoft learning paths?
2. **Skill Gap Analysis**: What gaps exist in the creator's content portfolio?
3. **Community Impact**: Evidence of community engagement and feedback
4. **Content Quality Metrics**: Technical accuracy, clarity, and pedagogical effectiveness
5. **Accessibility Score**: Rate content accessibility from 1-10 with improvement suggestions

### Accessibility Evaluation Criteria
- [ ] Captions available for video content
- [ ] Transcripts provided
- [ ] Alt-text for images and diagrams
- [ ] Screen reader compatibility
- [ ] Keyboard navigation support
- [ ] Color contrast compliance
- [ ] Font size and readability
- [ ] Language clarity and simplicity